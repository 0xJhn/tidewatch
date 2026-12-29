using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace TideWatch.Flow.Infrastructure.Gmgn;

public interface IGmgnConnection
{
    /// <exception cref="GmgnException">There was no usable answer.</exception>
    Task<T> SendAsync<T>(GmgnRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// The only class that sees the key. It asks for budget, sends the request and turns refusals into pauses.
/// It never retries: the feeds run again soon anyway, and a retry during a ban makes the ban longer.
/// </summary>
public sealed class GmgnConnection(
    HttpClient http,
    GmgnOptions options,
    GmgnBudget budget,
    GmgnCosts costs,
    GmgnPause pause,
    GmgnHealth health,
    TimeProvider clock,
    ILogger<GmgnConnection> logger) : IGmgnConnection
{
    public async Task<T> SendAsync<T>(GmgnRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await SendOnceAsync<T>(request, cancellationToken);
        }
        catch (GmgnException failure)
        {
            health.Failed(failure);
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or IOException
                                          || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            var failure = new GmgnException(GmgnProblem.Unavailable, "GMGN can't be reached or sent something unreadable.", exception);
            health.Failed(failure);
            throw failure;
        }
    }

    private async Task<T> SendOnceAsync<T>(GmgnRequest request, CancellationToken cancellationToken)
    {
        if (!options.HasKey)
        {
            throw new GmgnException(GmgnProblem.NoKey, "No GMGN key is set up yet.");
        }

        pause.ThrowIfActive();
        var cost = costs.Of(request);
        using var turn = await budget.TakeTurnAsync(cost, cancellationToken);
        // Someone else may have been refused while this call was waiting for its turn.
        pause.ThrowIfActive();

        using var message = ToMessage(request);
        using var response = await http.SendAsync(message, cancellationToken);
        var (limit, remaining) = (Number(response, "X-RateLimit-Limit"), Number(response, "X-RateLimit-Remaining"));
        turn.Learn(limit, remaining);
        logger.LogDebug("{Path} cost {Weight}: {Status}, {Remaining} of {Limit} left, reset {Reset}",
            request.Path, cost, (int)response.StatusCode, remaining, limit, Header(response, "X-RateLimit-Reset"));
        if (response.StatusCode != HttpStatusCode.OK)
        {
            throw await RefuseAsync(request, response, cancellationToken);
        }

        var answer = await response.Content.ReadFromJsonAsync<GmgnAnswer<T>>(GmgnJson.Options, cancellationToken);
        if (answer is not { Code: 0, Data: { } data })
        {
            throw new GmgnException(GmgnProblem.Unavailable, "GMGN had no data for this request.");
        }

        health.Answered(clock.GetUtcNow(), limit, remaining);
        return data;
    }

    private HttpRequestMessage ToMessage(GmgnRequest request)
    {
        // GMGN refuses a request without the current time, and one whose client_id it has seen before.
        var query = new Dictionary<string, string?>(request.Query.Select(q => KeyValuePair.Create(q.Key, (string?)q.Value)))
        {
            ["timestamp"] = clock.GetUtcNow().ToUnixTimeSeconds().ToString(),
            ["client_id"] = Guid.NewGuid().ToString(),
        };
        var message = new HttpRequestMessage(request.Method, QueryHelpers.AddQueryString(request.Path, query));
        message.Headers.Add("X-APIKEY", options.ApiKey!.Trim());
        message.Content = request.Body is null ? null : JsonContent.Create(request.Body);
        return message;
    }

    private async Task<GmgnException> RefuseAsync(
        GmgnRequest request, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var refusal = GmgnRefusal.Read(response.StatusCode, Header(response, "X-RateLimit-Reset"), body, clock.GetUtcNow());
        if (refusal.Cost is { } cost)
        {
            costs.Learn(request.Path, cost);
        }

        if (refusal.QuietUntil is { } until)
        {
            pause.Extend(until, refusal.Problem, refusal.Message);
        }

        return new GmgnException(refusal.Problem, refusal.Message);
    }

    private static int? Number(HttpResponseMessage response, string header) =>
        int.TryParse(Header(response, header), out var number) ? number : null;

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

    /// <summary>GMGN only answers over IPv4. On a network that prefers IPv6 it would refuse the key.</summary>
    public static SocketsHttpHandler CreateHandler() => new()
    {
        AutomaticDecompression = DecompressionMethods.All,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        AllowAutoRedirect = false, // A redirect would carry the key to another address.
        ConnectCallback = async (context, cancellationToken) =>
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(context.DnsEndPoint.Host, context.DnsEndPoint.Port, cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        },
    };
}

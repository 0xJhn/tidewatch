using System.Threading.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace TideWatch.ServiceDefaults.Http;

/// <summary>Waits for a free slot before each call, so we stay under a provider's limit.</summary>
public sealed class RateLimitingHandler(RateLimiter limiter) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var lease = await limiter.AcquireAsync(1, cancellationToken);
        if (!lease.IsAcquired)
        {
            throw new HttpRequestException($"Too many calls already waiting for {request.RequestUri?.Host}.");
        }

        return await base.SendAsync(request, cancellationToken);
    }
}

public static class RateLimitedHttpClientExtensions
{
    /// <summary>
    /// Adds a typed client that never exceeds <paramref name="callsPerMinute"/>, and that retries
    /// with back-off (honouring Retry-After) on 429 and 5xx. Every retry uses a slot too.
    /// </summary>
    public static IHttpClientBuilder AddRateLimitedClient<TClient, TImplementation>(
        this IServiceCollection services, Uri baseAddress, int callsPerMinute)
        where TClient : class
        where TImplementation : class, TClient
    {
        var limiter = new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
        {
            PermitLimit = callsPerMinute,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 6,
            QueueLimit = callsPerMinute * 5,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
        });

        var client = services.AddHttpClient<TClient, TImplementation>(http =>
        {
            http.BaseAddress = baseAddress;
            http.Timeout = Timeout.InfiniteTimeSpan;
            http.DefaultRequestHeaders.UserAgent.ParseAdd("dotnet-client/1.0");
        });
        client.AddStandardResilienceHandler(o =>
        {
            // Waiting for a rate-limit slot counts as part of an attempt, so allow for a full window.
            o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(90);
            o.CircuitBreaker.SamplingDuration = TimeSpan.FromMinutes(4);
            o.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(5);
            o.Retry.Delay = TimeSpan.FromSeconds(5);
            o.Retry.DelayGenerator = retry =>
                ValueTask.FromResult(RetryAfter.Read(retry.Outcome.Result, DateTimeOffset.UtcNow));
        });
        client.AddHttpMessageHandler(() => new RateLimitingHandler(limiter));
        return client;
    }
}

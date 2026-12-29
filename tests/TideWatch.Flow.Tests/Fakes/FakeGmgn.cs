using System.Net;
using System.Text;
using System.Text.Json;
using TideWatch.Flow.Infrastructure.Gmgn;

namespace TideWatch.Flow.Tests.Fakes;

/// <summary>Plays GMGN: answers each path with JSON and remembers what was asked.</summary>
internal sealed class FakeGmgn : HttpMessageHandler, IGmgnConnection
{
    public Dictionary<string, string> Answers { get; } = [];
    public List<(HttpMethod Method, Uri Uri, string? Key, string? Body)> Requests { get; } = [];
    public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
    public string? ErrorBody { get; set; }
    public Dictionary<string, string> Headers { get; } = [];

    /// <summary>For adapters: skips the wire, but reads the answer exactly like the real connection.</summary>
    public Task<T> SendAsync<T>(GmgnRequest request, CancellationToken cancellationToken)
    {
        Requests.Add((request.Method, new Uri("https://gmgn.test" + request.Path + "?" +
            string.Join('&', request.Query.Select(q => $"{q.Key}={q.Value}"))), null, JsonSerializer.Serialize(request.Body)));
        if (Status != HttpStatusCode.OK)
        {
            throw new GmgnException(GmgnProblem.Unavailable, "GMGN is down.");
        }

        return Task.FromResult(JsonSerializer.Deserialize<T>(Answers.GetValueOrDefault(request.Path, "{}"), GmgnJson.Options)!);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.Method, request.RequestUri!, request.Headers.GetValues("X-APIKEY").Single(),
            request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken)));
        var body = Status == HttpStatusCode.OK
            ? $$"""{"code":0,"data":{{Answers.GetValueOrDefault(request.RequestUri!.AbsolutePath, "{}")}}}"""
            : ErrorBody ?? "";
        var response = new HttpResponseMessage(Status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        foreach (var (name, value) in Headers)
        {
            response.Headers.Add(name, value);
        }

        return response;
    }
}

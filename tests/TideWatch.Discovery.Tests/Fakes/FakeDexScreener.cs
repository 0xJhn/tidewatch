using System.Net;
using System.Text;

namespace TideWatch.Discovery.Tests.Fakes;

/// <summary>Answers by path prefix, and with 404 for anything else.</summary>
public sealed class FakeDexScreener : HttpMessageHandler
{
    public Dictionary<string, string> Responses { get; } = [];
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath;
        Requests.Add(path);
        var json = Responses.FirstOrDefault(r => path.StartsWith(r.Key, StringComparison.Ordinal)).Value;
        return Task.FromResult(json is null
            ? new HttpResponseMessage(HttpStatusCode.NotFound)
            : new HttpResponseMessage { Content = new StringContent(json, Encoding.UTF8, "application/json") });
    }

    public HttpClient Client() => new(this) { BaseAddress = new Uri("https://dex.test/") };
}

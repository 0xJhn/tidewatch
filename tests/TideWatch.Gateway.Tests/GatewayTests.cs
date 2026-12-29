using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace TideWatch.Gateway.Tests;

public class GatewayTests
{
    [Theory]
    [InlineData("/api/tokens", "discovery")]
    [InlineData("/api/tokens/abc/snapshots?hours=2", "discovery")]
    [InlineData("/api/discovery/status", "discovery")]
    [InlineData("/api/themes", "themes")]
    [InlineData("/api/assignments/abc", "themes")]
    [InlineData("/api/theme-suggestions/frog/accept", "themes")]
    [InlineData("/api/trust?suspicion=High", "trust")]
    [InlineData("/api/radar/themes/ai", "radar")]
    [InlineData("/api/flow/brief", "flow")]
    [InlineData("/api/coins?list=5m", "flow")]
    [InlineData("/api/creators/abc", "flow")]
    [InlineData("/api/launches?stage=new", "flow")]
    [InlineData("/api/traders/abc", "flow")]
    [InlineData("/api/watchlist?address=abc", "flow")]
    [InlineData("/hubs/radar/negotiate", "radar")]
    public async Task Each_path_reaches_its_service_unchanged(string path, string service)
    {
        await using var backend = await EchoServer.StartAsync();
        await using var gateway = Gateway(service, backend.Address);

        var body = await gateway.CreateClient().GetStringAsync(path);

        Assert.Equal(path, body);
    }

    [Fact]
    public async Task Unknown_api_paths_are_404_and_responses_carry_security_headers()
    {
        await using var gateway = new WebApplicationFactory<Program>();

        var response = await gateway.CreateClient().GetAsync("/api/nothing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task A_foreign_host_name_is_refused()
    {
        await using var gateway = new WebApplicationFactory<Program>();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health") { Headers = { Host = "evil.example" } };

        Assert.Equal(HttpStatusCode.BadRequest, (await gateway.CreateClient().SendAsync(request)).StatusCode);
    }

    private static WebApplicationFactory<Program> Gateway(string service, string address) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.UseSetting($"ReverseProxy:Clusters:{service}:Destinations:service:Address", address));

    private sealed class EchoServer(WebApplication app) : IAsyncDisposable
    {
        public string Address => app.Urls.Single();

        public static async Task<EchoServer> StartAsync()
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            var app = builder.Build();
            app.MapFallback((HttpRequest r) => $"{r.Path}{r.QueryString}");
            await app.StartAsync();
            return new(app);
        }

        public async ValueTask DisposeAsync()
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}

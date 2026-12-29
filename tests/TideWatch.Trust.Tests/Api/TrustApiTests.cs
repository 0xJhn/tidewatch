using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Contracts;
using TideWatch.Trust.Domain;
using TideWatch.Trust.Infrastructure.Sources;
using TideWatch.Trust.Tests.Fakes;
using Wolverine;

namespace TideWatch.Trust.Tests.Api;

/// <summary>The whole service without network or background jobs. Tokens arrive through the real event handler.</summary>
public sealed class TrustServiceFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Trust:DeepChecksEnabled", "false");
        builder.UseSetting("Trust:DeepCheckInterval", "00:00:02");
        builder.UseSetting("GeckoTerminal:BaseUrl", "http://gecko.test/api/v2");
        builder.UseSetting("RugCheck:BaseUrl", "http://rug.test/");
        builder.ConfigureServices(services =>
        {
            services.DisableAllExternalWolverineTransports();
            services.AddSingleton<TimeProvider>(new FakeClock());
        });
    }

    public async ValueTask InitializeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(new MarketSnapshotsTaken(
                Sample.Noon,
                [
                    new("good", "p1", 100_000, 20_000, 300, 200, 8),
                    new("odd", "p2", 10_000, 90_000, 500, 500, 0.1m),
                    new("unknown-liquidity", null, null, 20_000, 300, 200, null),
                    new("bad", "p3", 10_000, 90_000, 500, 500, 0.1m),
                ]));
        }

        await Services.GetRequiredService<IEvidenceSink>().RecordAsync(
            new Dictionary<string, IDeepEvidence> { ["bad"] = new TraderStats(1_000, 50, Sample.Noon) },
            CancellationToken.None);
        await using var later = Services.CreateAsyncScope();
        await later.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(new CoinsSpotted(
            [new("odd", null), new("bad", true), new("never-seen", true)], Sample.Noon));
        Services.GetRequiredService<DeepCheckStatus>().Report("RugCheck", Sample.Noon, "down");
    }
}

public class TrustApiTests(TrustServiceFixture service) : IClassFixture<TrustServiceFixture>
{
    private readonly HttpClient _http = service.CreateClient();

    [Fact]
    public async Task A_score_has_the_agreed_shape()
    {
        var score = await _http.GetFromJsonAsync<JsonElement>("/api/trust/bad");

        Assert.Equal(
            ["tokenAddress", "suspicion", "trustedShare", "flags", "uniqueTradersH1", "deepCheckedAt", "scoredAt"],
            score.EnumerateObject().Select(p => p.Name));
        Assert.Equal("High", score.GetProperty("suspicion").GetString());
        Assert.Equal(0, score.GetProperty("trustedShare").GetDecimal());
        Assert.Equal(50, score.GetProperty("uniqueTradersH1").GetInt32());
        Assert.Equal(Sample.Noon, score.GetProperty("deepCheckedAt").GetDateTimeOffset());
        Assert.Equal(["code", "label", "detail"], score.GetProperty("flags")[0].EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task What_the_flow_service_spotted_becomes_a_flag() =>
        Assert.Contains("wash-trading", await _http.GetStringAsync("/api/trust/bad"));

    [Fact]
    public async Task Missing_data_scores_Low_with_nulls()
    {
        var score = await _http.GetFromJsonAsync<JsonElement>("/api/trust/unknown-liquidity");
        Assert.Equal("Low", score.GetProperty("suspicion").GetString());
        Assert.Equal(0, score.GetProperty("flags").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, score.GetProperty("uniqueTradersH1").ValueKind);
        Assert.Equal(JsonValueKind.Null, score.GetProperty("deepCheckedAt").ValueKind);
    }

    [Theory]
    [InlineData("", 4, "bad", "odd", "good", "unknown-liquidity")]
    [InlineData("?suspicion=High", 1, "bad")]
    [InlineData("?suspicion=low&take=1", 2, "good")]
    [InlineData("?skip=1&take=1", 4, "odd")]
    public async Task Lists_the_most_suspicious_first(string query, int total, params string[] addresses)
    {
        var page = await _http.GetFromJsonAsync<JsonElement>($"/api/trust{query}");
        Assert.Equal(total, page.GetProperty("total").GetInt32());
        Assert.Equal(addresses, page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("tokenAddress").GetString()));
    }

    [Theory]
    [InlineData("/api/trust/nobody", HttpStatusCode.NotFound)]
    [InlineData("/api/trust?suspicion=Extreme", HttpStatusCode.BadRequest)]
    [InlineData("/api/trust?take=201", HttpStatusCode.BadRequest)]
    [InlineData("/api/trust?skip=-1", HttpStatusCode.BadRequest)]
    public async Task Errors_are_problem_details(string url, HttpStatusCode status)
    {
        var response = await _http.GetAsync(url);
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Status_counts_every_level()
    {
        var status = await _http.GetStringAsync("/api/trust/status");
        Assert.Equal(
            """{"scored":4,"low":2,"medium":1,"high":1,"lastDeepCheckAt":"2026-12-29T12:00:00+00:00","lastError":"RugCheck: down"}""",
            status);
    }

    [Fact]
    public void Source_addresses_and_the_interval_come_from_configuration()
    {
        var clients = service.Services.GetRequiredService<IHttpClientFactory>();
        Assert.Equal("http://gecko.test/api/v2/", clients.CreateClient(nameof(GeckoTerminalSource)).BaseAddress?.AbsoluteUri);
        Assert.Equal("http://rug.test/", clients.CreateClient(nameof(RugCheckSource)).BaseAddress?.AbsoluteUri);
        Assert.Equal(TimeSpan.FromSeconds(2), service.Services.GetRequiredService<DeepCheckOptions>().DeepCheckInterval);
    }

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task Operational_endpoints_answer(string url) =>
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync(url)).StatusCode);
}

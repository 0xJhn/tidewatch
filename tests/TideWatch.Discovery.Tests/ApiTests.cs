using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Infrastructure;
using TideWatch.Discovery.Infrastructure.DexScreener;
using TideWatch.Discovery.Tests.Fakes;
using TideWatch.ServiceDefaults.Persistence;
using Wolverine;

namespace TideWatch.Discovery.Tests;

public class ApiTests(ApiTests.Api api) : IClassFixture<ApiTests.Api>
{
    private readonly HttpClient _http = api.CreateClient();

    [Fact]
    public async Task Tokens_come_busiest_first_and_in_pages()
    {
        var first = await Json("/api/tokens?take=2");
        var second = await Json("/api/tokens?skip=2&take=2");

        Assert.Equal((3, 3), ((int)first["total"]!, (int)second["total"]!));
        Assert.Equal(["Loud Dog", "Middle Cat"], Names(first));
        Assert.Equal(["Quiet Dog"], Names(second));
        Assert.Equal(900, (decimal)first["items"]![0]!["latest"]!["volumeH24"]!);
    }

    [Theory]
    [InlineData("sort=VolumeH24&descending=false", "Quiet Dog", "Middle Cat", "Loud Dog")]
    [InlineData("sort=Name&descending=true&search=dog&take=1", "Quiet Dog")]
    public async Task Tokens_can_be_sorted_before_they_are_cut_into_pages(string query, params string[] expected) =>
        Assert.Equal(expected, Names(await Json($"/api/tokens?{query}")));

    [Theory]
    [InlineData("dog", "Loud Dog", "Quiet Dog")]
    [InlineData("MID", "Middle Cat")]
    [InlineData(Api.Quiet, "Quiet Dog")]
    [InlineData("%25")]
    public async Task Search_looks_at_name_symbol_and_address(string search, params string[] expected) =>
        Assert.Equal(expected, Names(await Json($"/api/tokens?search={search}")));

    [Theory]
    [InlineData("/api/tokens?take=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/tokens?take=201", HttpStatusCode.BadRequest)]
    [InlineData("/api/tokens?skip=-1", HttpStatusCode.BadRequest)]
    [InlineData("/api/tokens?sort=Luck", HttpStatusCode.BadRequest)]
    [InlineData("/api/tokens/unknown", HttpStatusCode.NotFound)]
    [InlineData("/api/tokens/unknown/snapshots", HttpStatusCode.NotFound)]
    public async Task Errors_are_problem_details(string path, HttpStatusCode expected)
    {
        var response = await _http.GetAsync(path);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_token_has_exactly_the_agreed_fields()
    {
        var token = await Json($"/api/tokens/{Api.Loud}");

        Assert.Equal(
            ["address", "name", "symbol", "description", "imageUrl", "url", "themeHint", "pairCreatedAt",
             "firstSeenAt", "lastSeenAt", "latest"],
            token.AsObject().Select(p => p.Key));
        Assert.Equal(
            ["tokenAddress", "poolAddress", "priceUsd", "liquidityUsd", "marketCapUsd", "volumeH1", "volumeH24",
             "buysH1", "sellsH1", "priceChangeH1", "priceChangeH24", "pairCreatedAt", "takenAt"],
            token["latest"]!.AsObject().Select(p => p.Key));
        Assert.Equal("Loudest of all.", (string?)token["description"]);
    }

    [Fact]
    public async Task Snapshots_come_oldest_first_and_only_from_the_asked_hours()
    {
        var all = await Json($"/api/tokens/{Api.Loud}/snapshots");
        var recent = await Json($"/api/tokens/{Api.Loud}/snapshots?hours=1");

        Assert.Equal([api.Start, api.Start.AddHours(2)], all.AsArray().Select(s => (DateTimeOffset)s!["takenAt"]!));
        Assert.Single(recent.AsArray());
    }

    [Fact]
    public async Task Status_shows_the_last_runs()
    {
        var status = await Json("/api/discovery/status");

        Assert.Equal(3, (int)status["trackedTokens"]!);
        Assert.Equal(api.Start.AddHours(2), (DateTimeOffset)status["lastRefreshAt"]!);
        Assert.Null(status["lastError"]);
        var source = Assert.Single(status["sources"]!.AsArray())!.AsObject();
        Assert.Equal(["name", "lastRunAt", "lastFound", "lastError"], source.Select(p => p.Key));
        Assert.Equal(("latest-profiles", 3), ((string)source["name"]!, (int)source["lastFound"]!));
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    [InlineData("/openapi/v1.json")]
    public async Task Technical_endpoints_answer(string path) =>
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync(path)).StatusCode);

    private async Task<JsonNode> Json(string path) => (await _http.GetFromJsonAsync<JsonNode>(path))!;

    private static IEnumerable<string> Names(JsonNode page) =>
        page["items"]!.AsArray().Select(t => (string)t!["name"]!);

    /// <summary>The real service with a fake DEX Screener, filled by one discovery and one refresh.</summary>
    public sealed class Api : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string Loud = "Loudxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx";
        public const string Middle = "Midxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx";
        public const string Quiet = "Quietxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx";

        private readonly FakeClock _clock = new();
        private readonly string _database = Guid.NewGuid().ToString();
        private readonly FakeDexScreener _dexScreener = new();

        public Api() => Start = _clock.Now;

        public DateTimeOffset Start { get; }

        public async ValueTask InitializeAsync()
        {
            _dexScreener.Responses["/token-profiles/latest/v1"] = $$"""
                [{ "chainId": "solana", "tokenAddress": "{{Loud}}", "description": "Loudest of all." },
                 { "chainId": "solana", "tokenAddress": "{{Middle}}" }, { "chainId": "solana", "tokenAddress": "{{Quiet}}" }]
                """;
            _dexScreener.Responses["/tokens/v1/solana/"] =
                $"[{Pair(Loud, "Loud Dog", "LOUD", 900)},{Pair(Quiet, "Quiet Dog", "QUIET", 1)},{Pair(Middle, "Middle Cat", "MID", 50)}]";

            await using (var scope = Services.CreateAsyncScope())
            {
                await scope.ServiceProvider.GetRequiredService<DiscoverTokens>()
                    .RunAsync(scope.ServiceProvider.GetRequiredService<LatestProfilesSource>(), default);
            }

            _clock.Now = Start.AddHours(2);
            await using (var scope = Services.CreateAsyncScope())
            {
                await scope.ServiceProvider.GetRequiredService<RefreshMarkets>().RunAsync(default);
            }
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Discovery:RunJobs", "false");
            builder.UseSetting("Discovery:MinVolumeH24", "0");
            builder.ConfigureTestServices(services =>
            {
                services.DisableAllExternalWolverineTransports();
                services.AddSingleton<TimeProvider>(_clock);
                services.AddScoped<LatestProfilesSource>();
                services.AddScoped<IEventOutbox<DiscoveryDbContext>, SilentOutbox>();
                services.ConfigureDbContext<DiscoveryDbContext>(o => o.UseInMemoryDatabase(_database));
                services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => _dexScreener));
            });
        }

        private static string Pair(string address, string name, string symbol, int volume) => $$"""
            { "baseToken": { "address": "{{address}}", "name": "{{name}}", "symbol": "{{symbol}}" },
              "priceUsd": "1", "volume": { "h24": {{volume}} } }
            """;
    }

    private sealed class SilentOutbox(DiscoveryDbContext context) : IEventOutbox<DiscoveryDbContext>
    {
        public Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken) =>
            context.SaveChangesAsync(cancellationToken);
    }
}

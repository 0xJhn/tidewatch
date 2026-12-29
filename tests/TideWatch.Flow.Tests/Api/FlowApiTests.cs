using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TideWatch.Flow.Application;
using TideWatch.Flow.Contracts;
using TideWatch.Flow.Domain.Narratives;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;
using TideWatch.Flow.Infrastructure.Gmgn;
using TideWatch.Flow.Tests.Fakes;
using Wolverine;
using static TideWatch.Flow.Tests.Fakes.Sample;

namespace TideWatch.Flow.Tests.Api;

/// <summary>The whole service with GMGN played by a fake. Themes arrive through the real event handler.</summary>
public sealed class FlowServiceFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    internal FakeGmgn Gmgn { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Flow:RunJobs", "false");
        builder.UseSetting("Gmgn:ApiKey", "");
        builder.ConfigureServices(services =>
        {
            services.DisableAllExternalWolverineTransports();
            services.AddSingleton<TimeProvider>(new FakeClock());
            services.AddSingleton<IGmgnConnection>(Gmgn);
        });
    }

    public async ValueTask InitializeAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        Trade[] trades = [Buy("a", minute: -9), Buy("b", minute: -5), Buy("c", minute: -1), Sell("a", "exit", -2, kind: WalletKind.Kol)];
        await services.GetRequiredService<ITapeStore>().AddAsync(
            [.. trades.Select(t => new WatchedTrade(t, new TraderIdentity(t.Wallet, t.Kind, $"Name {t.Wallet}", null, null)))], default);
        await services.GetRequiredService<IMessageBus>().InvokeAsync(new ThemeAssigned(Address("coin"), "cats", "Cats", "🐱", Noon));
        services.GetRequiredService<LiveBoards>().Replace(LiveBoards.Hour, [GoodCoin("coin")]);
        services.GetRequiredService<RecentItems<Launch>>().Merge(
            Enumerable.Range(0, 3).Select(i => new Launch($"{i}", "Otter", "OT", $"{i}", 1, Noon.AddMinutes(-1))));
    }
}

public class FlowApiTests(FlowServiceFixture service) : IClassFixture<FlowServiceFixture>
{
    private readonly HttpClient _http = service.CreateClient();

    [Fact]
    public async Task Status_tells_that_there_is_no_key_yet()
    {
        var source = (await Get("/api/flow/status")).GetProperty("source");
        Assert.False(source.GetProperty("hasKey").GetBoolean());
        Assert.Equal("NoKey", source.GetProperty("problem").GetString());
    }

    [Fact]
    public async Task Setups_show_who_buys_what_and_whether_the_coin_is_sound()
    {
        var setups = await Get("/api/flow/setups");
        Assert.Equal(["Cluster", "Mixed"], setups.EnumerateArray().Select(s => s.GetProperty("state").GetString()));
        Assert.Equal("Clean", setups[0].GetProperty("verdict").GetString());
        Assert.Equal(3, setups[0].GetProperty("flow").GetProperty("smartBuyers").GetInt32());
    }

    [Theory]
    [InlineData("", 4)]
    [InlineData("?kind=Kol", 1)]
    [InlineData("?side=Buy&take=2", 2)]
    public async Task The_tape_can_be_narrowed_down(string query, int rows)
    {
        var tape = await Get("/api/flow/tape" + query);
        Assert.Equal(rows, tape.GetArrayLength());
        Assert.StartsWith("Name ", tape[0].GetProperty("trader").GetProperty("name").GetString());
    }

    [Fact]
    public async Task A_coin_card_combines_verdict_theme_and_flow()
    {
        var card = (await Get("/api/coins")).GetProperty("coins")[0];
        Assert.Equal("Clean", card.GetProperty("inspection").GetProperty("verdict").GetString());
        Assert.Equal("cats", card.GetProperty("theme").GetProperty("slug").GetString());
        Assert.Equal("Cluster", card.GetProperty("flow").GetProperty("state").GetString());
    }

    [Fact]
    public async Task Traders_that_came_first_are_on_top()
    {
        var traders = await Get("/api/traders");
        Assert.Equal("a", traders[0].GetProperty("trader").GetProperty("wallet").GetString());
        Assert.Equal(1, traders[0].GetProperty("early").GetInt32());
    }

    [Fact]
    public async Task The_brief_has_the_whole_market_on_one_page()
    {
        var brief = await Get("/api/flow/brief");
        Assert.Equal("cats", brief.GetProperty("narratives")[0].GetProperty("slug").GetString());
        Assert.Equal("otter", brief.GetProperty("words")[0].GetProperty("word").GetString());
        Assert.Equal(1, brief.GetProperty("buying").GetArrayLength());
        Assert.Equal(1, brief.GetProperty("earlyTraders").GetArrayLength());
    }

    [Fact]
    public async Task A_coin_page_asks_GMGN_once_for_the_same_coin()
    {
        var address = Address("asked");
        service.Gmgn.Answers["/v1/token/info"] = $$"""{"address":"{{address}}","symbol":"ASK","liquidity":"90000"}""";
        await Get($"/api/coins/{address}");
        var dossier = await Get($"/api/coins/{address}");
        Assert.Equal("ASK", dossier.GetProperty("card").GetProperty("coin").GetProperty("symbol").GetString());
        Assert.Equal(1, service.Gmgn.Requests.Count(r => r.Uri.AbsolutePath == "/v1/token/info" && r.Uri.Query.Contains(address)));
    }

    [Theory]
    [InlineData("/api/coins/nonsense", HttpStatusCode.BadRequest)]
    [InlineData("/api/coins?list=2h", HttpStatusCode.BadRequest)]
    [InlineData("/api/launches?stage=old", HttpStatusCode.BadRequest)]
    [InlineData("/api/traders/nonsense", HttpStatusCode.BadRequest)]
    [InlineData("/api/watchlist", HttpStatusCode.BadRequest)]
    [InlineData("/api/watchlist?address=nonsense", HttpStatusCode.BadRequest)]
    [InlineData("/api/flow/tape?take=501", HttpStatusCode.BadRequest)]
    public async Task Bad_questions_get_problem_details(string url, HttpStatusCode status)
    {
        var response = await _http.GetAsync(url);
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("/api/flow/alerts")]
    [InlineData("/api/flow/scorecard")]
    [InlineData("/api/flow/narratives")]
    [InlineData("/api/flow/words")]
    [InlineData("/api/flow/signals")]
    [InlineData("/api/flow/calls")]
    [InlineData("/api/launches")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/health")]
    public async Task Everything_answers_while_there_is_nothing_to_show(string url) =>
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync(url)).StatusCode);

    private Task<JsonElement> Get(string url) => _http.GetFromJsonAsync<JsonElement>(url);
}

public class WithoutAnswerTests
{
    [Fact]
    public async Task Says_why_when_GMGN_gives_no_answer()
    {
        await using var service = new FlowServiceFixture();
        service.Gmgn.Status = HttpStatusCode.BadGateway;
        var response = await service.CreateClient().GetAsync($"/api/coins/{Address("coin")}");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("GMGN is down.", "Unavailable"), (problem.GetProperty("title").GetString(), problem.GetProperty("code").GetString()));
    }
}

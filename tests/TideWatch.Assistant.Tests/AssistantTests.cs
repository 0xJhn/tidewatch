using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Client;

namespace TideWatch.Assistant.Tests;

public class AssistantTests
{
    private const string Now = """
        {"asOf":"2026-12-29T12:00:00Z","themes":[
          {"slug":"ai","name":"AI agents","stage":"Heating","growth":3.0,"trustedVolumeH1":900},
          {"slug":"frogs","name":"Frogs","stage":"Quiet","growth":null,"trustedVolumeH1":10}]}
        """;

    private const string Before = """
        {"asOf":"2026-12-29T06:00:00Z","themes":[
          {"slug":"ai","name":"AI agents","stage":"Steady","growth":1.0,"trustedVolumeH1":300},
          {"slug":"cats","name":"Cats","stage":"Fading","growth":0.5,"trustedVolumeH1":50}]}
        """;

    private const string Signals = """
        {"items":[{"at":"2026-12-29T11:00:00Z","themeSlug":"ai"},{"at":"2026-12-29T01:00:00Z","themeSlug":"cats"}],"total":2}
        """;

    private static readonly DateTimeOffset Since = DateTimeOffset.Parse("2026-12-29T06:00:00Z");

    [Fact]
    public void Biggest_moves_come_first_and_new_and_vanished_themes_are_kept()
    {
        var changes = RadarComparison.Compare(Json(Before), Json(Now), Json(Signals), Since);

        Assert.Equal(["ai", "cats", "frogs"], changes.Themes.Select(t => t.Slug));
        Assert.Equal(new ThemeMoment("Steady", 1.0, 300), changes.Themes[0].Before);
        Assert.Null(changes.Themes[1].Now);
        Assert.Null(changes.Themes[2].Before);
        Assert.Null(changes.Themes[2].Now!.Growth);
        Assert.Equal("ai", Assert.Single(changes.Signals).GetProperty("themeSlug").GetString());
    }

    [Fact]
    public void Missing_history_is_reported_instead_of_guessed()
    {
        var changes = RadarComparison.Compare(null, Json(Now), Json(Signals), Since);

        Assert.Null(changes.ComparedWith);
        Assert.All(changes.Themes, t => Assert.Null(t.Before));
    }

    [Fact]
    public async Task A_time_before_recording_started_is_not_used_to_compare()
    {
        var api = new FakeApi(
            new() { ["/api/radar"] = Now, ["/api/radar/signals?take=200"] = Signals },
            otherwise: """{"asOf":"2026-12-29T06:00:00Z","themes":[]}""");

        var changes = await new RadarTools(api, TimeProvider.System).WhatChanged(6, CancellationToken.None);

        Assert.Null(changes.ComparedWith);
    }

    [Fact]
    public async Task Claude_can_list_and_call_the_tools_and_none_of_them_write()
    {
        await using var app = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureTestServices(
            s => s.AddSingleton<ITideWatchApi>(new FakeApi(new() { ["/api/radar"] = Now }))));
        using var http = app.CreateClient();
        await using var mcp = await McpClient.CreateAsync(new HttpClientTransport(
            new() { Endpoint = new Uri(http.BaseAddress!, "/mcp"), TransportMode = HttpTransportMode.StreamableHttp }, http));

        var tools = await mcp.ListToolsAsync();
        var prompts = await mcp.ListPromptsAsync();
        var radar = await mcp.CallToolAsync("get_radar", new Dictionary<string, object?>());
        var unknown = await mcp.CallToolAsync("check_token", new Dictionary<string, object?> { ["address"] = "nope" });

        Assert.Equal(
            [
                "check_coin", "check_token", "get_coin_wallets", "get_creator", "get_flow_alerts", "get_market_brief",
                "get_narratives", "get_public_calls", "get_radar", "get_report_card", "get_smart_money_coins", "get_theme",
                "get_trader", "list_coins", "list_traders", "search_tokens", "what_changed"
            ],
            tools.Select(t => t.Name).Order());
        Assert.All(tools, t => Assert.True(t.ProtocolTool.Annotations?.ReadOnlyHint));
        Assert.Equal(["check_coin", "check_trader", "market_brief"], prompts.Select(p => p.Name).Order());
        Assert.NotEqual(true, radar.IsError);
        Assert.Contains("AI agents", JsonSerializer.Serialize(radar.Content));
        Assert.True(unknown.IsError);
    }

    [Fact]
    public async Task A_coin_report_has_the_chart_in_words_but_not_a_hundred_candles()
    {
        var api = new FakeApi(new()
        {
            ["/api/coins/abc"] = """{"card":{"coin":{"symbol":"OTTR"}}}""",
            ["/api/coins/abc/chart?size=FiveMinutes"] = """{"candles":[{"close":1}],"reading":{"pattern":"Uptrend"}}"""
        });

        var report = await new CoinTools(api).Check("abc", CancellationToken.None);

        Assert.Equal("Uptrend", report.Chart?.GetProperty("pattern").GetString());
        Assert.DoesNotContain("candles", JsonSerializer.Serialize(report));
    }

    [Fact]
    public async Task Lists_stay_short_enough_for_a_chat()
    {
        var api = new FakeApi(new()
        {
            ["/api/launches?stage=new"] = $$"""{"coins":[{{string.Join(',', Enumerable.Range(0, 80))}}]}"""
        });
        var tools = new CoinTools(api);

        Assert.Equal(15, (await tools.List(CoinList.NewLaunches)).Count);
        Assert.Equal(50, (await tools.List(CoinList.NewLaunches, take: 500)).Count);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "GMGN is not connected. Add your key.")]
    [InlineData(HttpStatusCode.BadRequest, "Invalid. This is not a Solana address.")]
    public async Task Claude_hears_why_a_service_cannot_answer(HttpStatusCode status, string expected)
    {
        using var http = new HttpClient(new Answer(status)) { BaseAddress = new("http://gateway") };

        var error = await Assert.ThrowsAsync<McpException>(
            () => new GatewayApi(http).GetAsync("/api/flow/brief", CancellationToken.None));

        Assert.Equal(expected, error.Message);
    }

    [Fact]
    public async Task Something_missing_is_null_and_not_an_error()
    {
        using var http = new HttpClient(new Answer(HttpStatusCode.NotFound)) { BaseAddress = new("http://gateway") };

        Assert.Null(await new GatewayApi(http).GetAsync("/api/coins/abc", CancellationToken.None));
    }

    private sealed class Answer(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(
                    status == HttpStatusCode.BadRequest
                        ? """{"title":"Invalid.","errors":{"address":["This is not a Solana address."]}}"""
                        : """{"title":"GMGN is not connected.","detail":"Add your key."}""",
                    Encoding.UTF8, "application/problem+json")
            });
    }

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;

    private sealed class FakeApi(Dictionary<string, string> responses, string? otherwise = null) : ITideWatchApi
    {
        public Task<JsonElement?> GetAsync(string path, CancellationToken cancellationToken) =>
            Task.FromResult<JsonElement?>(responses.GetValueOrDefault(path, otherwise!) is { } body ? Json(body) : null);
    }
}

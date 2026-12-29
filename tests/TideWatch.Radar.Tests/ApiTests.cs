using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TideWatch.Radar.Application;
using TideWatch.Radar.Contracts;
using TideWatch.Radar.Domain.Tokens;
using TideWatch.Radar.Infrastructure;
using Wolverine;

namespace TideWatch.Radar.Tests;

/// <summary>The real service with a fake clock. The timer is off: tests decide when the radar takes a turn.</summary>
public sealed class RadarApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _database = Guid.NewGuid().ToString();

    public FakeClock Clock { get; } = new();

    public ValueTask InitializeAsync()
    {
        _ = Server;
        return ValueTask.CompletedTask;
    }

    public async Task PublishAsync(object message)
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IMessageBus>().InvokeAsync(message);
    }

    public async Task RunCycleAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<RadarCycle>().RunAsync(default);
    }

    public override async ValueTask DisposeAsync()
    {
        await Services.GetRequiredService<IHost>().StopAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Messaging:ListenPort", "");
        builder.ConfigureTestServices(services =>
        {
            services.Remove(services.Single(s => s.ImplementationType == typeof(RadarTimer)));
            services.AddSingleton<TimeProvider>(Clock);
            services.AddDbContext<RadarDbContext>(o => o.UseInMemoryDatabase(_database));
        });
    }
}

/// <summary>One flow in one test class, because the service keeps its state between the tests.</summary>
public sealed class ApiTests(RadarApp app) : IClassFixture<RadarApp>
{
    [Theory]
    [InlineData("/api/radar?at=2020-01-01T00:00:00Z", """{"asOf":"2020-01-01T00:00:00+00:00","isLive":false,"tokensTracked":0,"rawVolumeH1":0,"trustedVolumeH1":0,"themes":[]}""")]
    [InlineData("/api/radar/signals", """{"items":[],"total":0}""")]
    public async Task Answers_sensibly_without_data(string path, string expected) =>
        Assert.Equal(expected, await app.CreateClient().GetStringAsync(path));

    [Theory]
    [InlineData("/api/radar/themes/nope", HttpStatusCode.NotFound)]
    [InlineData("/api/radar/themes/ai?hours=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/radar/themes/ai?hours=169", HttpStatusCode.BadRequest)]
    [InlineData("/api/radar/signals?take=201", HttpStatusCode.BadRequest)]
    [InlineData("/api/radar/signals?skip=-1", HttpStatusCode.BadRequest)]
    [InlineData("/api/radar?at=yesterday", HttpStatusCode.BadRequest)]
    [InlineData("/nothing-here", HttpStatusCode.NotFound)]
    public async Task Mistakes_get_problem_details(string path, HttpStatusCode expected)
    {
        using var response = await app.CreateClient().GetAsync(path);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Describes_itself_with_openapi() =>
        Assert.Contains("/api/radar/report-card", await app.CreateClient().GetStringAsync("/openapi/v1.json"));

    [Fact]
    public async Task Events_reach_the_api_and_everyone_on_the_hub()
    {
        using var socket = await ConnectToHubAsync();
        foreach (var address in new[] { "a", "b", "c" })
        {
            await app.PublishAsync(new ThemeAssigned(address, "ai", "AI agents", "🤖", app.Clock.Now));
            await app.PublishAsync(new TokenObserved(address, "Goat", "GOAT", null, "https://x.test", null, app.Clock.Now));
            await app.PublishAsync(new TrustScored(address, Suspicion.Medium, 0.5, [new("c", "l", "d")], app.Clock.Now));
        }

        await app.PublishAsync(new MarketSnapshotsTaken(app.Clock.Now, [.. new[] { "a", "b", "c" }.Select(address =>
            new MarketSnapshot(address, 0.5, null, null, 300, 2600, 4.2, null, app.Clock.Now.AddHours(-50)))]));
        await app.RunCycleAsync();

        var live = await GetAsync("/api/radar");
        var row = live.GetProperty("themes")[0];
        Assert.True(live.GetProperty("isLive").GetBoolean());
        Assert.Equal("Heating", row.GetProperty("stage").GetString());
        Assert.Equal(3, row.GetProperty("growth").GetDouble(), 6);
        Assert.Equal(450, row.GetProperty("sparkline")[0].GetDouble());

        var pushed = await ReceiveAsync(socket);
        Assert.Equal("radarUpdated", pushed.GetProperty("target").GetString());
        Assert.Equal(live.GetRawText(), pushed.GetProperty("arguments")[0].GetRawText());

        var detail = await GetAsync("/api/radar/themes/ai");
        var token = detail.GetProperty("tokens")[0];
        Assert.Equal("AI agents", detail.GetProperty("name").GetString());
        Assert.False(detail.TryGetProperty("row", out _));
        Assert.Equal("Heating", detail.GetProperty("history")[0].GetProperty("stage").GetString());
        Assert.Equal("GOAT", token.GetProperty("symbol").GetString());
        Assert.Equal("Medium", token.GetProperty("suspicion").GetString());
        Assert.Equal("l", token.GetProperty("flags")[0].GetProperty("label").GetString());

        var at = live.GetProperty("asOf").GetDateTimeOffset().UtcDateTime;
        var volume = await GetAsync($"/api/radar/volume?from={at.AddMinutes(-1):O}&to={at:O}");
        Assert.Equal(live.GetProperty("rawVolumeH1").GetDouble(), Assert.Single(volume.EnumerateArray()).GetProperty("rawVolumeH1").GetDouble());
        Assert.Empty((await GetAsync($"/api/radar/volume?from={at.AddMinutes(1):O}&to={at.AddMinutes(2):O}")).EnumerateArray());
        Assert.Equal(1, (await GetAsync("/api/radar/timeline")).GetProperty("points").GetInt32());
        Assert.Equal(JsonValueKind.Null, (await GetAsync("/api/radar/report-card")).GetProperty("horizons")[0].GetProperty("hitRate").ValueKind);
    }

    private async Task<JsonElement> GetAsync(string path) =>
        JsonElement.Parse(await app.CreateClient().GetStringAsync(path));

    private async Task<WebSocket> ConnectToHubAsync()
    {
        var socket = await app.Server.CreateWebSocketClient().ConnectAsync(new Uri("ws://localhost/hubs/radar"), default);
        await socket.SendAsync(
            Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}\u001e"), WebSocketMessageType.Text, true, default);
        await ReceiveAsync(socket);
        return socket;
    }

    /// <summary>The next hub message that is not a ping. SignalR ends each with a record separator.</summary>
    private static async Task<JsonElement> ReceiveAsync(WebSocket socket)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var buffer = new byte[64 * 1024];
        while (true)
        {
            var text = new StringBuilder();
            WebSocketReceiveResult part;
            do
            {
                part = await socket.ReceiveAsync(buffer, timeout.Token);
                text.Append(Encoding.UTF8.GetString(buffer, 0, part.Count));
            }
            while (!part.EndOfMessage);

            var message = JsonElement.Parse(text.ToString().Split('\u001e')[0]);
            if (!message.TryGetProperty("type", out var type) || type.GetInt32() != 6)
            {
                return message;
            }
        }
    }
}

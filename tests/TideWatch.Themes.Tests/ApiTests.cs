using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TideWatch.Themes.Contracts;
using TideWatch.Themes.Infrastructure;
using Wolverine;

namespace TideWatch.Themes.Tests;

/// <summary>The real service: HTTP, message handler and all, but without network transports.</summary>
public sealed class ThemesApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var database = Guid.NewGuid().ToString();
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.AddDbContext<ThemesDbContext>(o => o.UseInMemoryDatabase(database));
            services.DisableAllExternalWolverineTransports();
        });
    }

    public Task Observe(string address, string name) =>
        Services.GetRequiredService<IHost>().InvokeAsync(
            new TokenObserved(address, name, "", null, null, DateTimeOffset.UtcNow));

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public override async ValueTask DisposeAsync()
    {
        await Services.GetRequiredService<IHost>().StopAsync();
        await base.DisposeAsync();
    }
}

public sealed class ApiTests(ThemesApp app) : IClassFixture<ThemesApp>
{
    private readonly HttpClient _http = app.CreateClient();

    [Fact]
    public async Task Themes_can_be_created_read_changed_and_deleted()
    {
        await app.Observe("crud", "Zebra");

        var created = await _http.PostAsJsonAsync("/api/themes", Body("zebras", "zebra"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("/api/themes/zebras", created.Headers.Location!.AbsolutePath);
        var theme = await Read(created);
        Assert.Equal(1, (int)theme["tokenCount"]!);
        Assert.False((bool)theme["isBuiltIn"]!);
        Assert.Equal(
            ["description", "icon", "isBuiltIn", "keywords", "name", "slug", "tokenCount"],
            theme.AsObject().Select(p => p.Key).Order());

        var updated = await _http.PutAsJsonAsync("/api/themes/zebras", Body("zebras", "stripes"));
        Assert.Equal(0, (int)(await Read(updated))["tokenCount"]!);

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync("/api/themes/zebras")).StatusCode);
        await AssertProblem(HttpStatusCode.NotFound, await _http.GetAsync("/api/themes/zebras"));
        await AssertProblem(HttpStatusCode.NotFound, await _http.DeleteAsync("/api/themes/zebras"));
    }

    [Theory]
    [InlineData("Bad Slug", "x")]
    [InlineData("-dash", "x")]
    [InlineData("", "x")]
    [InlineData("fine", "!!!")]
    [InlineData("fine", "a keyword that is far longer than any keyword should be")]
    public async Task Invalid_themes_are_refused(string slug, string keyword) => await AssertProblem(
        HttpStatusCode.BadRequest, await _http.PostAsJsonAsync("/api/themes", Body(slug, keyword)));

    [Fact]
    public async Task Clashes_are_conflicts()
    {
        await AssertProblem(HttpStatusCode.Conflict, await _http.PostAsJsonAsync("/api/themes", Body("ai", "x")));
        await AssertProblem(HttpStatusCode.Conflict, await _http.DeleteAsync("/api/themes/unsorted"));
    }

    [Fact]
    public async Task A_token_can_be_assigned_by_hand_and_is_listed_there()
    {
        await app.Observe("manual", "Sushi");

        var response = await _http.PutAsJsonAsync("/api/assignments/manual", new { themeSlug = "x402" });

        Assert.Equal("Manual", (string)(await Read(response))["method"]!);
        var page = (await _http.GetFromJsonAsync<JsonNode>("/api/themes/x402/tokens?take=10"))!;
        Assert.Equal(1, (int)page["total"]!);
        Assert.Equal(
            ["assignedAt", "method", "name", "symbol", "themeSlug", "tokenAddress"],
            page["items"]![0]!.AsObject().Select(p => p.Key).Order());
        await AssertProblem(
            HttpStatusCode.NotFound, await _http.PutAsJsonAsync("/api/assignments/nobody", new { themeSlug = "ai" }));
        await AssertProblem(
            HttpStatusCode.BadRequest, await _http.PutAsJsonAsync("/api/assignments/manual", new { }));
    }

    [Theory]
    [InlineData("skip=-1")]
    [InlineData("take=0")]
    [InlineData("take=201")]
    public async Task Paging_has_limits(string query) => await AssertProblem(
        HttpStatusCode.BadRequest, await _http.GetAsync($"/api/themes/ai/tokens?{query}"));

    [Fact]
    public async Task A_suggestion_can_be_accepted()
    {
        for (var i = 0; i < 4; i++)
        {
            await app.Observe($"walnut{i}", $"Walnut {i}");
        }

        var suggestions = (await _http.GetFromJsonAsync<JsonArray>("/api/theme-suggestions"))!;
        Assert.Equal(["examples", "tokenCount", "word"], suggestions[0]!.AsObject().Select(p => p.Key).Order());

        var accepted = await _http.PostAsJsonAsync(
            "/api/theme-suggestions/walnut/accept", new { name = "Walnuts", icon = "🌰" });
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
        Assert.Equal(4, (int)(await Read(accepted))["tokenCount"]!);
        await AssertProblem(HttpStatusCode.NotFound, await _http.PostAsJsonAsync(
            "/api/theme-suggestions/walnut/accept", new { name = "Walnuts", icon = "🌰" }));
    }

    [Fact]
    public async Task Status_says_copilot_is_off()
    {
        var status = (await _http.GetFromJsonAsync<JsonNode>("/api/themes/status"))!;

        Assert.Equal(["assigned", "copilot", "unsorted"], status.AsObject().Select(p => p.Key).Order());
        Assert.Equal(
            """{"enabled":false,"promptsToday":0,"dailyLimit":20,"lastError":null}""",
            status["copilot"]!.ToJsonString());
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/api/themes")]
    public async Task Other_endpoints_answer(string path) => (await _http.GetAsync(path)).EnsureSuccessStatusCode();

    private static object Body(string slug, string keyword) =>
        new { slug, name = "Name", icon = "🌊", description = "", keywords = new[] { keyword } };

    private static async Task<JsonNode> Read(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonNode>())!;

    private static async Task AssertProblem(HttpStatusCode status, HttpResponseMessage response)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal((int)status, (int)(await Read(response))["status"]!);
    }
}

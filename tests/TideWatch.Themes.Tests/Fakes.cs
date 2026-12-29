using Microsoft.EntityFrameworkCore;
using TideWatch.ServiceDefaults.Persistence;
using TideWatch.Themes.Application.Copilot;
using TideWatch.Themes.Contracts;
using TideWatch.Themes.Domain;
using TideWatch.Themes.Infrastructure;

namespace TideWatch.Themes.Tests;

public sealed class FakeClock : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan time) => _now += time;
}

/// <summary>Everything "sent" during a test, across scopes.</summary>
public sealed class SentEvents : List<ThemeAssigned>;

public sealed class FakeOutbox(ThemesDbContext db, SentEvents sent) : IEventOutbox<ThemesDbContext>
{
    public async Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken)
    {
        await db.SaveChangesAsync(cancellationToken);
        sent.AddRange(events.Cast<ThemeAssigned>());
    }
}

public sealed class FakeCopilotChat : ICopilotChat
{
    public List<(string Instructions, string Data)> Prompts { get; } = [];
    public Func<string, string> Answer { get; set; } = _ => """{"answers":[]}""";
    public string? Unavailable { get; set; }

    public Task EnsureReadyAsync(CancellationToken cancellationToken) => Unavailable is null
        ? Task.CompletedTask
        : throw new CopilotUnavailableException(Unavailable);

    public Task<string> AskAsync(string instructions, string data, CancellationToken cancellationToken)
    {
        Prompts.Add((instructions, data));
        return Task.FromResult(Answer(data));
    }
}

public static class Some
{
    public static TokenAssignment Token(
        string name = "Nothing Special", string symbol = "XYZ", string? description = null, string? hint = null)
    {
        var token = new TokenAssignment("address", DateTimeOffset.UnixEpoch);
        token.Observe(name, symbol, description, hint, DateTimeOffset.UnixEpoch);
        return token;
    }

    public static Theme Theme(string slug, params string[] keywords) =>
        new(slug, new ThemeDetails(slug, "🌊", "", keywords));
}

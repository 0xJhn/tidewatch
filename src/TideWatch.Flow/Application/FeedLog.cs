using System.Collections.Concurrent;

namespace TideWatch.Flow.Application;

public sealed record FeedRun(string Name, DateTimeOffset? LastRunAt, int LastFound, string? LastError);

/// <summary>How the last run of every feed went.</summary>
public sealed class FeedLog
{
    private readonly ConcurrentDictionary<string, FeedRun> _runs = new();

    public IReadOnlyList<FeedRun> Runs => [.. _runs.Values.OrderBy(r => r.Name)];

    public void Ran(string name, DateTimeOffset at, int found) => _runs[name] = new(name, at, found, null);

    /// <summary>Keeps the time of the last good run, because that is how old the data on screen is.</summary>
    public void Failed(string name, string error) => _runs.AddOrUpdate(name,
        _ => new(name, null, 0, error), (_, run) => run with { LastError = error });
}

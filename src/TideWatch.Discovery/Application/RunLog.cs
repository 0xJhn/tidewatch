using System.Collections.Concurrent;

namespace TideWatch.Discovery.Application;

/// <summary>Remembers how the last runs went, for the status endpoint. Starts empty after a restart.</summary>
public sealed class RunLog
{
    private readonly ConcurrentDictionary<string, SourceStatus> _sources = new();
    private volatile RefreshRun _refresh = new(null, null);

    public DateTimeOffset? LastRefreshAt => _refresh.SucceededAt;
    public string? LastRefreshError => _refresh.Error;
    public IReadOnlyList<SourceStatus> Sources => [.. _sources.Values.OrderBy(s => s.Name, StringComparer.Ordinal)];

    public void SourceRan(string name, DateTimeOffset at, int found, string? error) =>
        _sources[name] = new SourceStatus(name, at, found, error);

    /// <summary>A refresh that skipped a few batches still counts, but keeps its error.</summary>
    public void Refreshed(DateTimeOffset at, string? error) => _refresh = new RefreshRun(at, error);

    public void RefreshFailed(string error) => _refresh = _refresh with { Error = error };

    private sealed record RefreshRun(DateTimeOffset? SucceededAt, string? Error);
}

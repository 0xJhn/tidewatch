using System.Collections.Concurrent;

namespace TideWatch.Trust.Application.DeepChecks;

/// <summary>How the last deep checks went, for the status endpoint. Lives as long as the process.</summary>
public sealed class DeepCheckStatus
{
    private readonly ConcurrentDictionary<string, SourceState> _sources = new();

    public DateTimeOffset? LastDeepCheckAt => _sources.Values.Max(s => s.LastSuccessAt);

    public string? LastError
    {
        get
        {
            var errors = _sources.Where(s => s.Value.Error is not null).OrderBy(s => s.Key).Select(s => $"{s.Key}: {s.Value.Error}");
            return string.Join("; ", errors) is { Length: > 0 } text ? text : null;
        }
    }

    /// <summary>Reports one source's finished round. A round without an error clears the previous one.</summary>
    public void Report(string source, DateTimeOffset? succeededAt, string? error) =>
        _sources.AddOrUpdate(
            source,
            new SourceState(succeededAt, error),
            (_, previous) => new SourceState(succeededAt ?? previous.LastSuccessAt, error));

    private sealed record SourceState(DateTimeOffset? LastSuccessAt, string? Error);
}

namespace TideWatch.Flow.Application;

/// <param name="Problem">A short code such as "NoKey" or "Paused". Null when the last call worked.</param>
public sealed record SourceHealth(
    bool HasKey, DateTimeOffset? LastAnswerAt, DateTimeOffset? PausedUntil, string? Problem, string? Message,
    int? PlanLimit, int? PlanRemaining);

/// <summary>How the connection to GMGN is doing. Never tells anything about the key except whether there is one.</summary>
public interface ISourceHealth
{
    SourceHealth Get();
}

namespace TideWatch.Flow.Infrastructure.Gmgn;

public enum GmgnProblem
{
    NoKey,
    KeyRefused,
    ClockOff,
    PlanTooSmall,
    Paused,
    Unavailable,
}

/// <summary>Why GMGN gave no answer. The message is safe to show: it never contains the key or the request.</summary>
public sealed class GmgnException(GmgnProblem problem, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public GmgnProblem Problem { get; } = problem;
}

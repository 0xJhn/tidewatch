namespace TideWatch.Trust.Application.DeepChecks;

/// <summary>Bound to the "Trust" configuration section.</summary>
public sealed class DeepCheckOptions
{
    public TimeSpan DeepCheckInterval { get; init; } = TimeSpan.FromMinutes(5);

    /// <summary>How soon to look again when no snapshots have arrived yet, for example just after a start.</summary>
    public TimeSpan RetryWhenIdle { get; init; } = TimeSpan.FromSeconds(15);

    /// <summary>Tokens per cycle, and how many of those places suspicious tokens may take before the busiest.</summary>
    public int TokensPerCycle { get; init; } = 60;
    public int SuspiciousPerCycle { get; init; } = 30;

    /// <summary>Tokens without a snapshot for this long are left alone.</summary>
    public TimeSpan ActiveWithin { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>RugCheck allows few calls, so it only sees the first tokens of a cycle that it has no answer for.</summary>
    public int InsiderChecksPerCycle { get; init; } = 10;

    /// <summary>Just under the evidence lifetime of an hour, so an answer is renewed before it expires.</summary>
    public TimeSpan ReuseInsiderAnswerFor { get; init; } = TimeSpan.FromMinutes(54);
}

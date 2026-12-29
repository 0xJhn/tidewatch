namespace TideWatch.Flow.Application;

/// <summary>Bound to the "Flow" configuration section. The feeds together spend about 1 of the Free plan's 5 units a second.</summary>
public sealed class FlowOptions
{
    public const string Section = "Flow";

    /// <summary>Turn off to run an instance that only serves the API.</summary>
    public bool RunJobs { get; init; } = true;

    /// <summary>Multiplies every interval. A paid plan can go below 1, a test far below.</summary>
    public double IntervalScale { get; init; } = 1;

    public TimeSpan TradeRetention { get; init; } = TimeSpan.FromHours(48);
}

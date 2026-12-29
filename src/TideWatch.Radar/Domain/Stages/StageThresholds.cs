namespace TideWatch.Radar.Domain.Stages;

public sealed class StageThresholds
{
    public const string Section = "StageThresholds";

    public int MinActiveTokens { get; init; } = 3;

    /// <summary>The same as Early: growth that comes from one coin must never read as an early theme.</summary>
    public double OneCoinGrowth { get; init; } = 1.2;
    public double OneCoinShare { get; init; } = 0.6;

    public double HeatingGrowth { get; init; } = 2;
    public double HeatingRisingShare { get; init; } = 0.4;

    /// <summary>From this many rising tokens on, the whole theme moves and not just one coin.</summary>
    public int BroadRising { get; init; } = 3;

    public double EarlyGrowth { get; init; } = 1.2;
    public double FadingGrowth { get; init; } = 0.8;
}

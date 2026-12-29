using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Domain.Stages;

public sealed class QuietRule(StageThresholds thresholds) : IStageRule
{
    public StageVerdict? Judge(ThemeNumbers n)
    {
        if (n.ActiveTokens < thresholds.MinActiveTokens)
        {
            return new(Stage.Quiet, n.ActiveTokens switch
            {
                0 => "No coins traded in the last hour",
                1 => "Only 1 coin traded in the last hour",
                _ => $"Only {n.ActiveTokens} coins traded in the last hour",
            });
        }

        return n.Growth is null
            ? new(Stage.Quiet, $"{n.ActiveTokens} coins traded, but there is no normal volume to compare with yet")
            : null;
    }
}

public sealed class OneCoinRule(StageThresholds thresholds) : IStageRule
{
    public StageVerdict? Judge(ThemeNumbers n) =>
        n.Growth >= thresholds.OneCoinGrowth
        && n.TopTokenShare > thresholds.OneCoinShare
        && n.TokensRising < thresholds.BroadRising
            ? new(Stage.OneCoin, $"One coin makes {n.TopTokenShare * 100:0}% of the volume, {n.Describe()}")
            : null;
}

public sealed class HeatingRule(StageThresholds thresholds) : IStageRule
{
    public StageVerdict? Judge(ThemeNumbers n) =>
        n.Growth >= thresholds.HeatingGrowth
        && n.TokensRising >= thresholds.BroadRising
        && (double)n.TokensRising / n.TokenCount >= thresholds.HeatingRisingShare
            ? new(Stage.Heating, n.Describe())
            : null;
}

public sealed class EarlyRule(StageThresholds thresholds) : IStageRule
{
    public StageVerdict? Judge(ThemeNumbers n) =>
        n.Growth >= thresholds.EarlyGrowth ? new(Stage.Early, $"Picking up: {n.Describe()}") : null;
}

public sealed class FadingRule(StageThresholds thresholds) : IStageRule
{
    public StageVerdict? Judge(ThemeNumbers n) =>
        n.Growth < thresholds.FadingGrowth ? new(Stage.Fading, $"Cooling down: {n.Describe()}") : null;
}

public sealed class SteadyRule : IStageRule
{
    public StageVerdict Judge(ThemeNumbers n) => new(Stage.Steady, $"Business as usual: {n.Describe()}");
}

file static class ReasonText
{
    public static string Describe(this ThemeNumbers n) =>
        $"{n.TokensRising} of {n.TokenCount} coins rising, {n.Growth:0.0}x normal volume";
}

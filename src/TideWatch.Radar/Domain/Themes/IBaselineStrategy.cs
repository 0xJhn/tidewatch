namespace TideWatch.Radar.Domain.Themes;

/// <summary>Knows one way to tell how much volume is normal for a theme.</summary>
public interface IBaselineStrategy
{
    /// <summary>Null when this strategy has too little to go on.</summary>
    Baseline? Measure(ThemeMarket market);
}

/// <summary>Two trusted volumes that may be compared with each other.</summary>
/// <param name="NormalVolumeH1">Always above zero.</param>
public sealed record Baseline(double CurrentVolumeH1, double NormalVolumeH1)
{
    public double Growth => CurrentVolumeH1 / NormalVolumeH1;
}

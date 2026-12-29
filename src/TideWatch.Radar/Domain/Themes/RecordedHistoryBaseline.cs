namespace TideWatch.Radar.Domain.Themes;

/// <summary>Normal is the theme's own average hour over the last day, once we have recorded enough of it.</summary>
public sealed class RecordedHistoryBaseline : IBaselineStrategy
{
    public static readonly TimeSpan Lookback = TimeSpan.FromHours(25);

    private const int HoursNeeded = 12;

    public Baseline? Measure(ThemeMarket market)
    {
        // Each volume covers the hour before it. Less than an hour old overlaps with now, so it is no baseline.
        var hours = market.History
            .Where(p => market.At - p.At >= TimeSpan.FromHours(1) && market.At - p.At < Lookback)
            .GroupBy(p => (int)(market.At - p.At).TotalHours)
            .Select(hour => hour.Average(p => p.TrustedVolumeH1))
            .ToList();
        if (hours.Count < HoursNeeded)
        {
            return null;
        }

        var normal = hours.Average();
        return normal > 0 ? new Baseline(market.Tokens.Sum(t => t.TrustedVolumeH1), normal) : null;
    }
}

namespace TideWatch.Radar.Domain.Themes;

/// <summary>Turns a theme's tokens into its numbers. The first baseline that has enough to go on is used.</summary>
public sealed class ThemeCalculator(IEnumerable<IBaselineStrategy> baselines)
{
    public ThemeNumbers Calculate(ThemeMarket market)
    {
        var tokens = market.Tokens;
        var trusted = tokens.Sum(t => t.TrustedVolumeH1);
        var baseline = baselines.Select(b => b.Measure(market)).FirstOrDefault(b => b is not null);

        // A price that moved on fake volume, or on none, did not really move.
        var realChanges = tokens
            .Where(t => t.TrustedVolumeH1 > 0 && t.PriceChangeH1 is not null)
            .Select(t => t.PriceChangeH1!.Value)
            .ToList();

        return new ThemeNumbers(
            TokenCount: tokens.Count,
            ActiveTokens: tokens.Count(t => t.VolumeH1 > 0),
            NewTokensH24: tokens.Count(t => t.AgeHoursAt(market.At) < 24),
            TokensRising: realChanges.Count(change => change > 0),
            RawVolumeH1: tokens.Sum(t => t.VolumeH1),
            TrustedVolumeH1: trusted,
            NormalVolumeH1: baseline?.NormalVolumeH1 ?? 0,
            Growth: baseline?.Growth,
            TopTokenShare: trusted > 0 ? tokens.Max(t => t.TrustedVolumeH1) / trusted : 0,
            MedianPriceChangeH1: realChanges.Median() ?? 0);
    }
}

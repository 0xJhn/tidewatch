using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Domain.Themes;

/// <summary>A token's numbers at one moment. Name, symbol and links barely change, so they are not repeated.</summary>
public sealed record TokenReading(
    string Address,
    double PriceUsd,
    double VolumeH1,
    double? LiquidityUsd,
    double? MarketCapUsd,
    double? PriceChangeH1,
    double? PriceChangeH24,
    double? AgeHours,
    Suspicion Suspicion,
    IReadOnlyList<TrustFlag> Flags)
{
    public static TokenReading Of(TrackedToken token, DateTimeOffset at) => new(
        token.Address,
        token.PriceUsd,
        token.VolumeH1,
        token.LiquidityUsd,
        token.MarketCapUsd,
        token.PriceChangeH1,
        token.PriceChangeH24,
        token.AgeHoursAt(at) is { } age ? Math.Round(age, 1) : null,
        token.Suspicion,
        token.Flags);
}

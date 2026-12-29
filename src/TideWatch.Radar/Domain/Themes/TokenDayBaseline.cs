using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Domain.Themes;

/// <summary>
/// Normal is each token's average hour over the rest of its last 24. Tokens too young for that, or of unknown
/// age, are left out of both volumes: they would otherwise pass for growth.
/// </summary>
public sealed class TokenDayBaseline : IBaselineStrategy
{
    private const double MinAgeHours = 2;

    public Baseline? Measure(ThemeMarket market)
    {
        double current = 0, normal = 0;
        foreach (var token in market.Tokens)
        {
            if (token.AgeHoursAt(market.At) is { } age and >= MinAgeHours)
            {
                current += token.TrustedVolumeH1;
                normal += NormalHour(token, age) * token.TrustedShare;
            }
        }

        return normal > 0 ? new Baseline(current, normal) : null;
    }

    private static double NormalHour(TrackedToken token, double ageHours) =>
        Math.Max(0, token.VolumeH24 - token.VolumeH1) / Math.Clamp(ageHours - 1, 1, 23);
}

using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Domain.Themes;

/// <summary>The whole radar at one recorded moment.</summary>
public sealed class RadarMoment
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(7);

    // Every snapshot of the last hours, then one per quarter: a week of minutes would not fit in memory.
    private static readonly TimeSpan FullDetailRetention = TimeSpan.FromHours(6);
    private static readonly TimeSpan Quarter = TimeSpan.FromMinutes(15);

    public required DateTimeOffset At { get; init; }
    public required DateTimeOffset KeepUntil { get; init; }
    public required int TokensTracked { get; init; }
    public required double RawVolumeH1 { get; init; }
    public required double TrustedVolumeH1 { get; init; }
    public required List<ThemeSnapshot> Themes { get; init; }

    public static RadarMoment Record(
        DateTimeOffset at,
        DateTimeOffset? previousAt,
        IReadOnlyCollection<TrackedToken> tokens,
        List<ThemeSnapshot> themes)
    {
        var opensQuarter = previousAt is not { } previous || QuarterOf(previous) != QuarterOf(at);
        return new RadarMoment
        {
            At = at,
            KeepUntil = at + (opensQuarter ? Retention : FullDetailRetention),
            TokensTracked = tokens.Count,
            RawVolumeH1 = tokens.Sum(t => t.VolumeH1),
            TrustedVolumeH1 = tokens.Sum(t => t.TrustedVolumeH1),
            Themes = themes,
        };
    }

    private static long QuarterOf(DateTimeOffset at) => at.UtcTicks / Quarter.Ticks;
}

using TideWatch.Radar.Domain.Signals;
using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Application.Queries;

public sealed record Page<T>(IReadOnlyList<T> Items, int Total);

public sealed record RadarView(
    DateTimeOffset AsOf,
    bool IsLive,
    int TokensTracked,
    double RawVolumeH1,
    double TrustedVolumeH1,
    IReadOnlyList<ThemeRow> Themes);

public record ThemeRow(
    string Slug,
    string Name,
    string? Icon,
    Stage Stage,
    string Reason,
    double RawVolumeH1,
    double TrustedVolumeH1,
    double NormalVolumeH1,
    double? Growth,
    int TokensRising,
    int TokenCount,
    int NewTokensH24,
    double TopTokenShare,
    double MedianPriceChangeH1)
{
    /// <summary>Trusted volume over the last hours, oldest first.</summary>
    public IReadOnlyList<double> Sparkline { get; init; } = [];
}

public sealed record ThemeDetail : ThemeRow
{
    public ThemeDetail(
        ThemeRow row, DateTimeOffset asOf, IReadOnlyList<HistoryPoint> history, IReadOnlyList<TokenRow> tokens)
        : base(row)
    {
        AsOf = asOf;
        History = history;
        Tokens = tokens;
    }

    public DateTimeOffset AsOf { get; }

    /// <summary>Oldest first.</summary>
    public IReadOnlyList<HistoryPoint> History { get; }

    /// <summary>The busiest tokens of that moment, busiest first.</summary>
    public IReadOnlyList<TokenRow> Tokens { get; }
}

public sealed record HistoryPoint(
    DateTimeOffset At, double RawVolumeH1, double TrustedVolumeH1, double? Growth, Stage Stage);

public sealed record TokenRow(
    string Address,
    string Name,
    string Symbol,
    string? ImageUrl,
    string Url,
    double PriceUsd,
    double VolumeH1,
    double? LiquidityUsd,
    double? MarketCapUsd,
    double? PriceChangeH1,
    double? PriceChangeH24,
    double? AgeHours,
    Suspicion Suspicion,
    IReadOnlyList<TrustFlag> Flags);

public sealed record Timeline(DateTimeOffset? From, DateTimeOffset? To, int Points);

public sealed record VolumeSample(DateTimeOffset At, double RawVolumeH1, double TrustedVolumeH1);

/// <param name="Outcomes">Only the ones that could be graded.</param>
public sealed record SignalView(
    Guid Id,
    DateTimeOffset At,
    string ThemeSlug,
    string ThemeName,
    string? Icon,
    Stage From,
    Stage To,
    string Reason,
    IReadOnlyList<OutcomeView> Outcomes)
{
    public static SignalView Of(Signal signal) => new(
        signal.Id,
        signal.At,
        signal.ThemeSlug,
        signal.ThemeName,
        signal.Icon,
        signal.From,
        signal.To,
        signal.Reason,
        [.. signal.Outcomes
            .Where(o => o.MedianPriceChange is not null)
            .OrderBy(o => o.HorizonHours)
            .Select(o => new OutcomeView(o.HorizonHours, o.MedianPriceChange!.Value, o.MedianPriceChange > 0))]);
}

public sealed record OutcomeView(int HorizonHours, double MedianPriceChange, bool WasRight);

/// <param name="Graded">Signals with at least one graded outcome.</param>
/// <param name="Pending">Signals without one that are still waiting for their first.</param>
public sealed record ReportCard(int Graded, int Pending, IReadOnlyList<HorizonScore> Horizons);

/// <summary>Rates and changes are percentages: 12.5 means 12.5%. The baseline is "just sort by volume".</summary>
public sealed record HorizonScore(
    int HorizonHours,
    int Signals,
    int Right,
    double? HitRate,
    double? MedianPriceChange,
    double? BaselineHitRate,
    double? BaselineMedianPriceChange);

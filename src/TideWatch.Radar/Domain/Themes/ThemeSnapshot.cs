using TideWatch.Radar.Domain.Stages;

namespace TideWatch.Radar.Domain.Themes;

/// <summary>One theme at one recorded moment. Never changes afterwards.</summary>
public sealed class ThemeSnapshot
{
    private const int TokensKept = 20;

    public required DateTimeOffset At { get; init; }
    public required string Slug { get; init; }
    public required string Name { get; init; }
    public string? Icon { get; init; }

    public required Stage Stage { get; init; }
    public required string Reason { get; init; }
    public required Stage SettledStage { get; init; }
    public required DateTimeOffset TrackedSince { get; init; }

    public required int TokenCount { get; init; }
    public required int NewTokensH24 { get; init; }
    public required int TokensRising { get; init; }
    public required double RawVolumeH1 { get; init; }
    public required double TrustedVolumeH1 { get; init; }
    public required double NormalVolumeH1 { get; init; }
    public double? Growth { get; init; }
    public required double TopTokenShare { get; init; }
    public required double MedianPriceChangeH1 { get; init; }

    /// <summary>The busiest tokens of that moment, busiest first. See <see cref="PackedTokens"/>.</summary>
    public required byte[] TopTokens { get; init; }

    public static ThemeSnapshot Take(
        Theme theme, ThemeMarket market, ThemeNumbers numbers, StageVerdict verdict, StageProgress progress) => new()
        {
            At = market.At,
            Slug = theme.Slug,
            Name = theme.Name,
            Icon = theme.Icon,
            Stage = verdict.Stage,
            Reason = verdict.Reason,
            SettledStage = progress.Settled,
            TrackedSince = progress.TrackedSince,
            TokenCount = numbers.TokenCount,
            NewTokensH24 = numbers.NewTokensH24,
            TokensRising = numbers.TokensRising,
            RawVolumeH1 = numbers.RawVolumeH1,
            TrustedVolumeH1 = numbers.TrustedVolumeH1,
            NormalVolumeH1 = numbers.NormalVolumeH1,
            Growth = numbers.Growth,
            TopTokenShare = numbers.TopTokenShare,
            MedianPriceChangeH1 = numbers.MedianPriceChangeH1,
            TopTokens = PackedTokens.Pack([.. market.Tokens
                .OrderByDescending(t => t.VolumeH1)
                .Take(TokensKept)
                .Select(t => TokenReading.Of(t, market.At))]),
        };
}

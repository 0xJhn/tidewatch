namespace TideWatch.Radar.Domain.Themes;

/// <param name="ActiveTokens">Tokens that traded in the last hour.</param>
/// <param name="NormalVolumeH1">What growth is measured against. Zero without a baseline.</param>
/// <param name="Growth">1 is normal, null means there is no baseline yet.</param>
/// <param name="TopTokenShare">The busiest token's part of the trusted volume, 0 to 1.</param>
public sealed record ThemeNumbers(
    int TokenCount,
    int ActiveTokens,
    int NewTokensH24,
    int TokensRising,
    double RawVolumeH1,
    double TrustedVolumeH1,
    double NormalVolumeH1,
    double? Growth,
    double TopTokenShare,
    double MedianPriceChangeH1);

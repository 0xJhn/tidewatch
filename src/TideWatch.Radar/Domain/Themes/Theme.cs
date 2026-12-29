using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Domain.Themes;

public sealed record Theme(string Slug, string Name, string? Icon)
{
    /// <summary>Where the themes service puts tokens that fit nowhere. Not a theme, so never ranked.</summary>
    public const string Unsorted = "unsorted";
}

public sealed record VolumePoint(DateTimeOffset At, double TrustedVolumeH1);

/// <summary>Everything known about a theme's market at one moment.</summary>
/// <param name="Tokens">The theme's tokens with fresh market data.</param>
/// <param name="History">The theme's earlier trusted volumes.</param>
public sealed record ThemeMarket(
    DateTimeOffset At, IReadOnlyList<TrackedToken> Tokens, IReadOnlyList<VolumePoint> History);

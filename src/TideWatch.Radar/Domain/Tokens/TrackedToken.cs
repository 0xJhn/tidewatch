namespace TideWatch.Radar.Domain.Tokens;

/// <summary>
/// The latest known state of a token. It starts as a stub and each kind of news fills its own part,
/// so events may arrive in any order. News older than what is stored is ignored.
/// </summary>
public sealed class TrackedToken(string address)
{
    /// <summary>Market data older than this says nothing about now.</summary>
    public static readonly TimeSpan MaxMarketAge = TimeSpan.FromMinutes(30);

    public string Address { get; private set; } = address;

    public string Name { get; private set; } = "";
    public string Symbol { get; private set; } = "";
    public string? ImageUrl { get; private set; }
    public string Url { get; private set; } = "";
    public DateTimeOffset? FirstPairCreatedAt { get; private set; }
    public DateTimeOffset? ProfileAt { get; private set; }

    public double PriceUsd { get; private set; }
    public double? LiquidityUsd { get; private set; }
    public double? MarketCapUsd { get; private set; }
    public double VolumeH1 { get; private set; }
    public double VolumeH24 { get; private set; }
    public double? PriceChangeH1 { get; private set; }
    public double? PriceChangeH24 { get; private set; }
    public DateTimeOffset? MarketPairCreatedAt { get; private set; }
    public DateTimeOffset? MarketAt { get; private set; }

    public string? ThemeSlug { get; private set; }
    public string? ThemeName { get; private set; }
    public string? ThemeIcon { get; private set; }
    public DateTimeOffset? ThemeAt { get; private set; }

    public Suspicion Suspicion { get; private set; }
    public double TrustedShare { get; private set; } = 1;
    public IReadOnlyList<TrustFlag> Flags { get; private set; } = [];
    public DateTimeOffset? TrustAt { get; private set; }

    public double TrustedVolumeH1 => VolumeH1 * TrustedShare;

    /// <summary>Null when unknown. The volumes belong to the market's pair, so its age goes first.</summary>
    public double? AgeHoursAt(DateTimeOffset at) =>
        (MarketPairCreatedAt ?? FirstPairCreatedAt) is { } created ? Math.Max(0, (at - created).TotalHours) : null;

    public void Apply(ProfileChange change)
    {
        if (change.At < ProfileAt)
        {
            return;
        }

        Name = change.Name;
        Symbol = change.Symbol;
        ImageUrl = change.ImageUrl;
        Url = change.Url;
        FirstPairCreatedAt = change.PairCreatedAt;
        ProfileAt = change.At;
    }

    public void Apply(MarketChange change)
    {
        if (change.At < MarketAt)
        {
            return;
        }

        PriceUsd = change.PriceUsd;
        LiquidityUsd = change.LiquidityUsd;
        MarketCapUsd = change.MarketCapUsd;
        VolumeH1 = change.VolumeH1;
        VolumeH24 = change.VolumeH24;
        PriceChangeH1 = change.PriceChangeH1;
        PriceChangeH24 = change.PriceChangeH24;
        MarketPairCreatedAt = change.PairCreatedAt;
        MarketAt = change.At;
    }

    public void Apply(ThemeChange change)
    {
        if (change.At < ThemeAt)
        {
            return;
        }

        ThemeSlug = change.Slug;
        ThemeName = change.Name;
        ThemeIcon = change.Icon;
        ThemeAt = change.At;
    }

    public void Apply(TrustChange change)
    {
        if (change.At < TrustAt)
        {
            return;
        }

        Suspicion = change.Suspicion;
        TrustedShare = change.TrustedShare;
        Flags = change.Flags;
        TrustAt = change.At;
    }
}

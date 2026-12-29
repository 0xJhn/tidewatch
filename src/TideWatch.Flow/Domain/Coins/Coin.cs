namespace TideWatch.Flow.Domain.Coins;

/// <summary>
/// What GMGN knows about a coin right now. Null means "not known", which is never the same as "fine".
/// Shares go from 0 to 1, changes are percentages.
/// </summary>
public sealed record Coin
{
    public required string Address { get; init; }
    public required string Name { get; init; }
    public required string Symbol { get; init; }
    public string? LogoUrl { get; init; }

    public decimal? PriceUsd { get; init; }
    public decimal? MarketCapUsd { get; init; }
    public decimal? HighestMarketCapUsd { get; init; }
    public decimal? LiquidityUsd { get; init; }
    public decimal? VolumeUsd { get; init; }
    public decimal? Buys { get; init; }
    public decimal? Sells { get; init; }
    public decimal? Change5m { get; init; }
    public decimal? Change1h { get; init; }

    public decimal? Holders { get; init; }
    public decimal? Top10Share { get; init; }
    public decimal? SmartWallets { get; init; }
    public decimal? KolWallets { get; init; }
    public decimal? Snipers { get; init; }
    public decimal? BundledShare { get; init; }
    public decimal? InsiderShare { get; init; }
    public decimal? BotShare { get; init; }
    public decimal? FreshWalletShare { get; init; }
    public decimal? RugRisk { get; init; }
    public bool? IsWashTraded { get; init; }
    public bool? MintRevoked { get; init; }
    public bool? FreezeRevoked { get; init; }
    public decimal? SameImageCoins { get; init; }

    public string? Creator { get; init; }
    public bool? CreatorSoldOut { get; init; }
    public decimal? CreatorShare { get; init; }
    public decimal? CreatorCoins { get; init; }
    public decimal? CreatorGraduatedShare { get; init; }
    public bool? IsCommunityTakeover { get; init; }

    public string? Launchpad { get; init; }
    /// <summary>How full the launch curve is. 1 means the coin graduated to an open market.</summary>
    public decimal? Progress { get; init; }
    /// <summary>When trading opened, or the launch itself while it has no open market yet.</summary>
    public DateTimeOffset? CreatedAt { get; init; }

    public string? XUrl { get; init; }
    public decimal? XFollowers { get; init; }
    public string? Website { get; init; }
    public string? Telegram { get; init; }
    public decimal? Visitors { get; init; }

    /// <summary>GMGN leaves these out when asked about one coin, but includes them in its lists.</summary>
    public Coin WithGapsFrom(Coin? listed) => listed is null ? this : this with
    {
        RugRisk = RugRisk ?? listed.RugRisk,
        IsWashTraded = IsWashTraded ?? listed.IsWashTraded,
        CreatorCoins = CreatorCoins ?? listed.CreatorCoins,
        CreatorGraduatedShare = CreatorGraduatedShare ?? listed.CreatorGraduatedShare,
        XFollowers = XFollowers ?? listed.XFollowers,
    };

    /// <summary>Still on its launch curve, where liquidity is small by design.</summary>
    public bool IsLaunching => Progress < 1;
}

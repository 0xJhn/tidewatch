namespace TideWatch.Flow.Domain.Trades;

public enum TradeSide
{
    Buy,
    Sell,
}

public enum WalletKind
{
    /// <summary>GMGN calls the wallet smart money because of its trading record.</summary>
    Smart,
    /// <summary>The wallet belongs to someone with a following.</summary>
    Kol,
}

/// <summary>One buy or sell by a wallet worth watching.</summary>
public sealed record Trade(
    string Id,
    DateTimeOffset At,
    string Wallet,
    WalletKind Kind,
    TradeSide Side,
    string CoinAddress,
    string Symbol,
    string? LogoUrl,
    decimal AmountUsd,
    decimal PriceUsd,
    decimal? MarketCapUsd);

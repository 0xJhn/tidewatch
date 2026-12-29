namespace TideWatch.Flow.Domain.Trades;

/// <summary>What the watched wallets did with one coin during a window. Every wallet counts once.</summary>
public sealed record CoinFlow(
    string Address,
    string Symbol,
    string? LogoUrl,
    int SmartBuyers,
    int KolBuyers,
    int SmartSellers,
    int KolSellers,
    decimal BoughtUsd,
    decimal SoldUsd,
    decimal? AverageBuyPrice,
    decimal LastPriceUsd,
    decimal? MarketCapUsd,
    DateTimeOffset FirstTradeAt,
    DateTimeOffset LastTradeAt)
{
    public int Buyers => SmartBuyers + KolBuyers;
    public int Sellers => SmartSellers + KolSellers;
    public decimal NetUsd => BoughtUsd - SoldUsd;

    /// <summary>
    /// A wallet stands on the side of its latest trade: someone who bought and then sold is a seller.
    /// Wallets that go in and out of one coin over and over are bots, and are left out.
    /// </summary>
    public static IReadOnlyList<CoinFlow> From(IEnumerable<Trade> trades) =>
        [.. trades.GroupBy(t => t.CoinAddress).Select(Summarise).OfType<CoinFlow>()];

    private static CoinFlow? Summarise(IGrouping<string, Trade> coin)
    {
        var wallets = coin.GroupBy(t => t.Wallet).Where(w => !IsChurning(w)).ToList();
        if (wallets.Count == 0)
        {
            return null;
        }

        var trades = wallets.SelectMany(w => w).OrderBy(t => t.At).ToList();
        var stands = wallets.Select(w => w.MaxBy(t => t.At)!).ToList();
        var buys = trades.Where(t => t.Side == TradeSide.Buy).ToList();
        var last = trades[^1];
        return new(
            coin.Key, last.Symbol, last.LogoUrl,
            Count(TradeSide.Buy, WalletKind.Smart), Count(TradeSide.Buy, WalletKind.Kol),
            Count(TradeSide.Sell, WalletKind.Smart), Count(TradeSide.Sell, WalletKind.Kol),
            buys.Sum(t => t.AmountUsd), trades.Where(t => t.Side == TradeSide.Sell).Sum(t => t.AmountUsd),
            AveragePrice(buys), last.PriceUsd, last.MarketCapUsd, trades[0].At, last.At);

        int Count(TradeSide side, WalletKind kind) => stands.Count(t => t.Side == side && t.Kind == kind);
    }

    private static bool IsChurning(IEnumerable<Trade> wallet)
    {
        const int roundTrips = 3;
        var sides = wallet.ToLookup(t => t.Side);
        return sides[TradeSide.Buy].Count() >= roundTrips && sides[TradeSide.Sell].Count() >= roundTrips;
    }

    private static decimal? AveragePrice(List<Trade> buys)
    {
        var coins = buys.Where(t => t.PriceUsd > 0).Sum(t => t.AmountUsd / t.PriceUsd);
        return coins > 0 ? buys.Where(t => t.PriceUsd > 0).Sum(t => t.AmountUsd) / coins : null;
    }
}

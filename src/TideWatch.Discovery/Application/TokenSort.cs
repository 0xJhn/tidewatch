namespace TideWatch.Discovery.Application;

public enum TokenSort
{
    Name,
    Price,
    ChangeH1,
    ChangeH24,
    VolumeH1,
    VolumeH24,
    Trades,
    Liquidity,
    MarketCap,
    Age,
}

public static class TokenOrder
{
    /// <summary>Tokens without the value come last, whichever way the list runs.</summary>
    public static IEnumerable<TokenView> Sort(IEnumerable<TokenView> tokens, TokenSort sort, bool descending)
    {
        return sort switch
        {
            TokenSort.Name => By(t => t.Symbol.ToUpperInvariant()),
            TokenSort.Price => By(t => t.Latest?.PriceUsd),
            TokenSort.ChangeH1 => By(t => t.Latest?.PriceChangeH1),
            TokenSort.ChangeH24 => By(t => t.Latest?.PriceChangeH24),
            TokenSort.VolumeH1 => By(t => t.Latest?.VolumeH1),
            TokenSort.Trades => By(t => t.Latest?.BuysH1 + t.Latest?.SellsH1),
            TokenSort.Liquidity => By(t => t.Latest?.LiquidityUsd),
            TokenSort.MarketCap => By(t => t.Latest?.MarketCapUsd),
            // The oldest token has the highest age but the lowest date.
            TokenSort.Age => By(t => -t.PairCreatedAt?.ToUnixTimeSeconds()),
            _ => By(t => t.Latest?.VolumeH24),
        };

        IEnumerable<TokenView> By<TKey>(Func<TokenView, TKey> key)
        {
            var known = tokens.OrderBy(t => key(t) is null);
            return (descending ? known.ThenByDescending(key) : known.ThenBy(key)).ThenBy(t => t.Address, StringComparer.Ordinal);
        }
    }
}

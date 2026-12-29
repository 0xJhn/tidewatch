namespace TideWatch.Discovery.Domain;

/// <summary>One pool that trades a token: how the token is presented there, and its market.</summary>
public sealed record TokenListing(string Name, string Symbol, string Url, string? ImageUrl, MarketSnapshot Snapshot)
{
    /// <summary>
    /// The deepest pool sets the price. Pools on a launchpad curve report no liquidity at all,
    /// so without it the busiest pool wins.
    /// </summary>
    public static TokenListing? PickMain(IEnumerable<TokenListing> listings) =>
        listings.MaxBy(l => (l.Snapshot.LiquidityUsd ?? 0, l.Snapshot.VolumeH24));
}

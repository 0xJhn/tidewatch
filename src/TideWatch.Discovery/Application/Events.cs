using TideWatch.Discovery.Contracts;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Application;

internal static class Events
{
    public static TokenObserved Observed(Token token, DateTimeOffset at) => new(
        token.Address, token.Name, token.Symbol, token.Description, token.ImageUrl, token.Url, token.ThemeHint,
        token.PairCreatedAt, at);

    /// <summary>One message for the snapshots of one batch, which all share a moment.</summary>
    public static MarketSnapshotsTaken SnapshotsTaken(IReadOnlyList<MarketSnapshot> snapshots) =>
        new(snapshots[0].TakenAt, [.. snapshots.Select(Market)]);

    private static TokenMarket Market(MarketSnapshot s) => new(
        s.TokenAddress, s.PoolAddress, s.PriceUsd, s.LiquidityUsd, s.MarketCapUsd, s.VolumeH1, s.VolumeH24,
        s.BuysH1, s.SellsH1, s.PriceChangeH1, s.PriceChangeH24, s.PairCreatedAt);
}

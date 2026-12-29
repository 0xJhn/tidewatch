using TideWatch.Trust.Contracts;
using TideWatch.Trust.Domain;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace TideWatch.Trust.Application;

public static class MarketSnapshotsTakenHandler
{
    /// <summary>A deep check may save the same token at the same moment; trying again with fresh data solves it.</summary>
    public static void Configure(HandlerChain chain) =>
        chain.OnAnyException().RetryWithCooldown(
            TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(1));

    public static Task Handle(MarketSnapshotsTaken message, TrustScoring scoring, CancellationToken cancellationToken) =>
        scoring.RecordMarketAsync(
            message.Snapshots
                .DistinctBy(s => s.TokenAddress)
                .ToDictionary(s => s.TokenAddress, s => ToActivity(s, message.TakenAt)),
            cancellationToken);

    private static MarketActivity ToActivity(MarketSnapshot snapshot, DateTimeOffset takenAt) => new(
        takenAt.ToUniversalTime(),
        snapshot.PoolAddress,
        snapshot.VolumeH1,
        snapshot.LiquidityUsd,
        snapshot.BuysH1,
        snapshot.SellsH1,
        snapshot.PriceChangeH1);
}

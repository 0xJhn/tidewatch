using Wolverine.Attributes;

namespace TideWatch.Trust.Contracts;

[MessageIdentity("tidewatch.market-snapshots-taken")]
public sealed record MarketSnapshotsTaken(DateTimeOffset TakenAt, IReadOnlyList<MarketSnapshot> Snapshots);

public sealed record MarketSnapshot(
    string TokenAddress,
    string? PoolAddress,
    decimal? LiquidityUsd,
    decimal VolumeH1,
    int BuysH1,
    int SellsH1,
    decimal? PriceChangeH1);

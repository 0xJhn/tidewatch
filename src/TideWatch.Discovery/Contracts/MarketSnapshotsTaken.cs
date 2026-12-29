using Wolverine.Attributes;

namespace TideWatch.Discovery.Contracts;

[MessageIdentity("tidewatch.market-snapshots-taken")]
public sealed record MarketSnapshotsTaken(DateTimeOffset TakenAt, IReadOnlyList<TokenMarket> Snapshots);

public sealed record TokenMarket(
    string TokenAddress,
    string? PoolAddress,
    decimal PriceUsd,
    decimal? LiquidityUsd,
    decimal? MarketCapUsd,
    decimal VolumeH1,
    decimal VolumeH24,
    int BuysH1,
    int SellsH1,
    decimal? PriceChangeH1,
    decimal? PriceChangeH24,
    DateTimeOffset? PairCreatedAt);

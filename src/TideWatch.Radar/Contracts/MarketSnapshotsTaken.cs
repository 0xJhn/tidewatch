using Wolverine.Attributes;

namespace TideWatch.Radar.Contracts;

[MessageIdentity("tidewatch.market-snapshots-taken")]
public sealed record MarketSnapshotsTaken(DateTimeOffset TakenAt, IReadOnlyList<MarketSnapshot> Snapshots);

public sealed record MarketSnapshot(
    string TokenAddress,
    double PriceUsd,
    double? LiquidityUsd,
    double? MarketCapUsd,
    double VolumeH1,
    double VolumeH24,
    double? PriceChangeH1,
    double? PriceChangeH24,
    DateTimeOffset? PairCreatedAt);

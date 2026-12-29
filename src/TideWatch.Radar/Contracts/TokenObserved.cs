using Wolverine.Attributes;

namespace TideWatch.Radar.Contracts;

[MessageIdentity("tidewatch.token-observed")]
public sealed record TokenObserved(
    string TokenAddress,
    string Name,
    string Symbol,
    string? ImageUrl,
    string Url,
    DateTimeOffset? PairCreatedAt,
    DateTimeOffset ObservedAt);

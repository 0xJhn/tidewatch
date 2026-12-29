using Wolverine.Attributes;

namespace TideWatch.Discovery.Contracts;

[MessageIdentity("tidewatch.token-observed")]
public sealed record TokenObserved(
    string TokenAddress,
    string Name,
    string Symbol,
    string? Description,
    string? ImageUrl,
    string Url,
    string? ThemeHint,
    DateTimeOffset? PairCreatedAt,
    DateTimeOffset ObservedAt);

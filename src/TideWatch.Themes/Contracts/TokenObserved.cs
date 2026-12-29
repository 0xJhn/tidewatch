using Wolverine.Attributes;

namespace TideWatch.Themes.Contracts;

[MessageIdentity("tidewatch.token-observed")]
public sealed record TokenObserved(
    string TokenAddress,
    string Name,
    string Symbol,
    string? Description,
    string? ThemeHint,
    DateTimeOffset ObservedAt);

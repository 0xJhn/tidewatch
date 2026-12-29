using Wolverine.Attributes;

namespace TideWatch.Trust.Contracts;

[MessageIdentity("tidewatch.coins-spotted")]
public sealed record CoinsSpotted(IReadOnlyList<CoinSpotted> Coins, DateTimeOffset SpottedAt);

/// <param name="IsWashTraded">Null when nobody checked.</param>
public sealed record CoinSpotted(string TokenAddress, bool? IsWashTraded);

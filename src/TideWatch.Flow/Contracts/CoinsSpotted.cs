using Wolverine.Attributes;

namespace TideWatch.Flow.Contracts;

[MessageIdentity("tidewatch.coins-spotted")]
public sealed record CoinsSpotted(IReadOnlyList<CoinSpotted> Coins, DateTimeOffset SpottedAt);

public sealed record CoinSpotted(string TokenAddress, string? ImageUrl, bool? IsWashTraded);

using Wolverine.Attributes;

namespace TideWatch.Discovery.Contracts;

/// <summary>Coins that real money looks at right now, according to the flow service.</summary>
[MessageIdentity("tidewatch.coins-spotted")]
public sealed record CoinsSpotted(IReadOnlyList<CoinSpotted> Coins, DateTimeOffset SpottedAt);

public sealed record CoinSpotted(string TokenAddress, string? ImageUrl);

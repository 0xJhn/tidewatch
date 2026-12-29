namespace TideWatch.Flow.Domain.Coins;

/// <summary>A coin that deserves to be followed, and whether GMGN calls its volume fake, where that is known.</summary>
public sealed record SpottedCoin(string Address, string? LogoUrl, bool? IsWashTraded);

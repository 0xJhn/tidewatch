namespace TideWatch.Flow.Domain.Calls;

public enum SignalType
{
    SmartMoneyBuy,
    KolBuy,
    PriceSpike,
    AllTimeHigh,
    CommunityTakeover,
    CreatorClaim,
}

/// <summary>Something GMGN noticed about a coin.</summary>
/// <param name="Times">How often this coin set off a signal so far.</param>
public sealed record MarketSignal(
    string Id, DateTimeOffset At, SignalType Type, string CoinAddress, string Name, string Symbol, string? LogoUrl,
    decimal? MarketCapThenUsd, decimal? MarketCapUsd, int Times);

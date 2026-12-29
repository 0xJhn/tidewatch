using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Domain;
using TideWatch.Trust.Domain.Flags;

namespace TideWatch.Trust.Tests.Fakes;

internal static class Sample
{
    public static readonly DateTimeOffset Noon = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
    public static readonly FlagThresholds Thresholds = new();

    public static TrustAssessor Assessor { get; } = new(
        [
            new RepeatTradersFlag(Thresholds),
            new ThinLiquidityFlag(Thresholds),
            new EmptyPoolFlag(Thresholds),
            new FlatPriceFlag(Thresholds),
            new BalancedTradesFlag(Thresholds),
            new LinkedInsidersFlag(Thresholds),
            new WashTradingFlag(Thresholds),
        ],
        new SuspicionPolicy(Thresholds));

    /// <summary>A busy token that trips nothing.</summary>
    public static MarketActivity Market(
        DateTimeOffset? takenAt = null, decimal volume = 20_000, decimal? liquidity = 100_000,
        int buys = 300, int sells = 200, decimal? priceChange = 8, string? pool = "pool") =>
        new(takenAt ?? Noon, pool, volume, liquidity, buys, sells, priceChange);

    /// <summary>Trips thin-liquidity, flat-price and balanced-trades: 3 points, Medium.</summary>
    public static MarketActivity FakedMarket(DateTimeOffset? takenAt = null) =>
        Market(takenAt, volume: 90_000, liquidity: 10_000, buys: 500, sells: 500, priceChange: 0.1m);

    public static DeepCheckCandidate Candidate(
        string address, decimal volume = 0, int weight = 0, string? pool = "", DateTimeOffset? insidersCheckedAt = null) =>
        new(address, pool == "" ? $"{address}-pool" : pool, volume, weight, insidersCheckedAt);
}

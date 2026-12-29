using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application.Feeds;

/// <summary>
/// Picks the coins worth following and passes them on, so the radar's themes are built from coins that
/// real money looks at instead of from every coin someone paid to list.
/// </summary>
public sealed class SpotlightFeed(LiveBoards boards, ITapeStore tape, ISpotlight spotlight, TimeProvider clock) : IFeed
{
    private const decimal FewestDollars = 10_000;
    private const int FewestBuyers = 2;

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var bought = CoinFlow.From(await tape.GetTradesAsync(clock.GetUtcNow().AddHours(-1), cancellationToken))
            .Where(f => f.Buyers >= FewestBuyers)
            .Select(f => new SpottedCoin(f.Address, f.LogoUrl, null));
        var trending = LiveBoards.Windows.Append(LiveBoards.Searched)
            .SelectMany(boards.CoinsOf)
            .Where(c => c.LiquidityUsd >= FewestDollars)
            .Select(c => new SpottedCoin(c.Address, c.LogoUrl, c.IsWashTraded));

        // Trending first: those say whether the volume is real.
        var coins = trending.Concat(bought).DistinctBy(c => c.Address).ToList();
        if (coins.Count > 0)
        {
            await spotlight.PublishAsync(coins, cancellationToken);
        }

        return coins.Count;
    }
}

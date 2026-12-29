using TideWatch.Flow.Domain;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application.Queries;

/// <param name="Early">Shared coins it bought before most others.</param>
/// <param name="Shared">Coins that at least two other watched wallets bought too.</param>
public sealed record TraderRow(
    TraderTag Trader, TraderStats? Stats, IReadOnlyList<CheckResult> Checks,
    int Trades, int Coins, int Early, int Shared, decimal NetUsd, DateTimeOffset? LastTradeAt);

public sealed record TraderProfile(TraderRow Row, IReadOnlyList<Trade> Trades);

public sealed class TraderQueries(
    ITapeStore tape, ITraderStore traders, ITraderStatsSource source, TraderInspector inspector, TimeProvider clock)
{
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);
    private const int TradesShown = 100;

    /// <summary>The wallets that traded in the last day. Whoever is early most often comes first.</summary>
    public async Task<IReadOnlyList<TraderRow>> GetBoardAsync(CancellationToken cancellationToken)
    {
        var since = clock.GetUtcNow() - Window;
        var trades = await tape.GetTradesAsync(since, cancellationToken);
        var early = EarlyBuys.Count(trades);
        var byWallet = trades.ToLookup(t => t.Wallet);
        return
        [
            .. (await traders.GetActiveAsync(since, cancellationToken))
                .Select(t => ToRow(t, [.. byWallet[t.Wallet]], early))
                .OrderByDescending(r => r.Early).ThenByDescending(r => r.Stats?.ProfitUsd ?? decimal.MinValue),
        ];
    }

    /// <summary>Works for any wallet, also for one that never showed up here.</summary>
    public async Task<TraderProfile?> FindAsync(string wallet, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var known = await traders.FindAsync(wallet, cancellationToken);
        var trader = known ?? new Trader(wallet);
        if (trader.Stats is null)
        {
            var stats = await source.GetStatsAsync(wallet, cancellationToken);
            if (stats is null && known is null)
            {
                return null;
            }

            trader.Measured(stats, now);
        }

        var trades = await tape.GetTradesAsync(now - Window, cancellationToken);
        var own = trades.Where(t => t.Wallet == wallet).ToList();
        return new(ToRow(trader, own, EarlyBuys.Count(trades)), [.. own.OrderByDescending(t => t.At).Take(TradesShown)]);
    }

    private TraderRow ToRow(Trader trader, List<Trade> trades, IReadOnlyDictionary<string, EarlyRecord> early)
    {
        var record = early.GetValueOrDefault(trader.Wallet) ?? new EarlyRecord(0, 0);
        var isWatched = trader.LastTradeAt != default;
        return new(
            new(trader.Wallet, trader.Name, trader.XHandle, trader.AvatarUrl, isWatched ? trader.Kind : null),
            trader.Stats, inspector.Inspect(trader.Stats),
            trades.Count, trades.Select(t => t.CoinAddress).Distinct().Count(), record.Early, record.Shared,
            trades.Sum(t => t.Side == TradeSide.Buy ? t.AmountUsd : -t.AmountUsd), isWatched ? trader.LastTradeAt : null);
    }
}

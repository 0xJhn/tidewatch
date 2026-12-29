using Microsoft.EntityFrameworkCore;
using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Infrastructure.Storage;

public sealed class TapeStore(FlowDbContext context) : ITapeStore
{
    public async Task<IReadOnlyList<Trade>> GetTradesAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        await context.Trades.AsNoTracking().Where(t => t.At > since).ToListAsync(cancellationToken);

    public async Task<int> AddAsync(IReadOnlyList<WatchedTrade> trades, CancellationToken cancellationToken)
    {
        var ids = trades.Select(t => t.Trade.Id).ToList();
        var known = await context.Trades.Where(t => ids.Contains(t.Id)).Select(t => t.Id).ToHashSetAsync(cancellationToken);
        var fresh = trades.Where(t => !known.Contains(t.Trade.Id)).ToList();
        context.Trades.AddRange(fresh.Select(t => t.Trade));
        await MeetAsync(fresh, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return fresh.Count;
    }

    public async Task RemoveTradesBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        // Not ExecuteDelete: the in-memory database doesn't support it.
        context.Trades.RemoveRange(await context.Trades.Where(t => t.At < cutoff).ToListAsync(cancellationToken));
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task MeetAsync(List<WatchedTrade> trades, CancellationToken cancellationToken)
    {
        var wallets = trades.Select(t => t.Trade.Wallet).Distinct().ToList();
        var known = await context.Traders.Where(t => wallets.Contains(t.Wallet)).ToDictionaryAsync(t => t.Wallet, cancellationToken);
        foreach (var (trade, identity) in trades)
        {
            if (!known.TryGetValue(trade.Wallet, out var trader))
            {
                trader = known[trade.Wallet] = context.Traders.Add(new Trader(trade.Wallet)).Entity;
            }

            trader.Seen(identity, trade.At);
        }
    }
}

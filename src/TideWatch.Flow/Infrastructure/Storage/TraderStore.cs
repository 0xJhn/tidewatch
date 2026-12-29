using Microsoft.EntityFrameworkCore;
using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Traders;

namespace TideWatch.Flow.Infrastructure.Storage;

public sealed class TraderStore(FlowDbContext context) : ITraderStore
{
    public async Task<IReadOnlyList<Trader>> GetActiveAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        await context.Traders.AsNoTracking().Where(t => t.LastTradeAt > since).ToListAsync(cancellationToken);

    public Task<Trader?> FindAsync(string wallet, CancellationToken cancellationToken) =>
        context.Traders.AsNoTracking().FirstOrDefaultAsync(t => t.Wallet == wallet, cancellationToken);

    public async Task SaveStatsAsync(string wallet, TraderStats? stats, DateTimeOffset at, CancellationToken cancellationToken)
    {
        if (await context.Traders.FirstOrDefaultAsync(t => t.Wallet == wallet, cancellationToken) is not { } trader)
        {
            return;
        }

        trader.Measured(stats, at);
        await context.SaveChangesAsync(cancellationToken);
    }
}

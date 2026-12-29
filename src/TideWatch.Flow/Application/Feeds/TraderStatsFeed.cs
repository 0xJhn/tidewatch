namespace TideWatch.Flow.Application.Feeds;

/// <summary>Measures one wallet per run, the one that waited longest, so the figures never use up the budget.</summary>
public sealed class TraderStatsFeed(ITraderStatsSource source, ITraderStore traders, TimeProvider clock) : IFeed
{
    private static readonly TimeSpan Active = TimeSpan.FromHours(24);
    private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(30);

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var next = (await traders.GetActiveAsync(now - Active, cancellationToken))
            .Where(t => t.AskedAt is null || t.AskedAt < now - Fresh)
            .OrderBy(t => t.AskedAt ?? DateTimeOffset.MinValue).ThenByDescending(t => t.LastTradeAt)
            .FirstOrDefault();
        if (next is null)
        {
            return 0;
        }

        var stats = await source.GetStatsAsync(next.Wallet, cancellationToken);
        await traders.SaveStatsAsync(next.Wallet, stats, now, cancellationToken);
        return stats is null ? 0 : 1;
    }
}

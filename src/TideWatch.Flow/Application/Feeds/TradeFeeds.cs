using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application.Feeds;

/// <summary>Reads smart money and KOLs in one go, because a wallet that is both appears on both lists.</summary>
public sealed class TapeFeed(ITradeSource source, ITapeStore tape) : IFeed
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var smart = await source.GetLatestAsync(WalletKind.Smart, cancellationToken);
        var kols = await source.GetLatestAsync(WalletKind.Kol, cancellationToken);
        return await tape.AddAsync([.. smart.Concat(kols).DistinctBy(t => t.Trade.Id)], cancellationToken);
    }
}

public sealed class TapeCleanup(ITapeStore tape, FlowOptions options, TimeProvider clock) : IFeed
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        await tape.RemoveTradesBeforeAsync(clock.GetUtcNow() - options.TradeRetention, cancellationToken);
        return 0;
    }
}

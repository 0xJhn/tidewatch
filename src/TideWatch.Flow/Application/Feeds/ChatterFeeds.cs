using TideWatch.Flow.Domain.Calls;

namespace TideWatch.Flow.Application.Feeds;

public sealed class SignalFeed(ISignalSource source, RecentItems<MarketSignal> signals) : IFeed
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var found = await source.GetSignalsAsync(cancellationToken);
        signals.Merge(found);
        return found.Count;
    }
}

public sealed class CallFeed(ICallSource source, RecentItems<CoinCall> calls) : IFeed
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var found = await source.GetCallsAsync(cancellationToken);
        calls.Merge(found);
        return found.Count;
    }
}

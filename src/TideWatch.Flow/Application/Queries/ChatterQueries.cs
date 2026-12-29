using TideWatch.Flow.Domain.Calls;

namespace TideWatch.Flow.Application.Queries;

public sealed record CallRow(CoinCall Call, CallerRecord Record);

public sealed class ChatterQueries(RecentItems<CoinCall> calls, RecentItems<MarketSignal> signals)
{
    public IReadOnlyList<CallRow> GetCalls(int take)
    {
        var all = calls.Newest();
        var records = CallerRecord.From(all);
        return [.. all.Take(take).Select(c => new CallRow(c, records[c.Wallet]))];
    }

    public IReadOnlyList<MarketSignal> GetSignals(SignalType? type, int take) =>
        [.. signals.Newest().Where(s => type is null || s.Type == type).Take(take)];
}

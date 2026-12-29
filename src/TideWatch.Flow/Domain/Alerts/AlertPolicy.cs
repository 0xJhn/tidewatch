using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Domain.Alerts;

/// <summary>Decides what is news: a coin in a telling situation that it wasn't in already.</summary>
public static class AlertPolicy
{
    /// <summary>The same situation counts as news again after this long.</summary>
    public static readonly TimeSpan Memory = TimeSpan.FromHours(6);

    /// <param name="recent">The alerts raised within <see cref="Memory"/>.</param>
    public static IReadOnlyList<FlowReading> SelectNews(IEnumerable<FlowReading> readings, IEnumerable<FlowAlert> recent)
    {
        var latest = recent.GroupBy(a => a.CoinAddress).ToDictionary(a => a.Key, a => a.MaxBy(x => x.At)!.State);
        return
        [
            .. readings.Where(r => r.State != FlowState.Mixed
                                   && r.Flow.LastPriceUsd > 0
                                   && (!latest.TryGetValue(r.Flow.Address, out var last) || last != r.State)),
        ];
    }
}

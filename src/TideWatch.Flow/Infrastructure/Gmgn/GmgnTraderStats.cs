using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Traders;

namespace TideWatch.Flow.Infrastructure.Gmgn;

public sealed class GmgnTraderStats(IGmgnConnection gmgn, TimeProvider clock) : ITraderStatsSource
{
    public async Task<TraderStats?> GetStatsAsync(string wallet, CancellationToken cancellationToken)
    {
        var answer = await gmgn.SendAsync<GmgnWalletStats>(
            GmgnRequest.Get("/v1/user/wallet_stats", 3, ("chain", "sol"), ("wallet_address", wallet), ("period", "7d")), cancellationToken);
        var pnl = answer.PnlStat;
        if (answer.Buy is not > 0 && answer.Sell is not > 0)
        {
            return null;
        }

        return new(
            answer.RealizedProfit, answer.RealizedProfitPnl, pnl?.Winrate, GmgnValues.Count(pnl?.TokenNum),
            GmgnValues.Count(pnl?.Doubled) + GmgnValues.Count(pnl?.Fivefold), GmgnValues.Count(pnl?.LostOverHalf),
            GmgnValues.Count(answer.Buy), GmgnValues.Count(answer.Sell),
            pnl?.AvgHoldingPeriod is > 0 ? GmgnValues.Count(pnl.AvgHoldingPeriod) : null, clock.GetUtcNow());
    }
}

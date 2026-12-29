namespace TideWatch.Trust.Domain.Flags;

public sealed class RepeatTradersFlag(FlagThresholds thresholds) : IVolumeFlag
{
    public Flag? Check(Evidence evidence)
    {
        if (evidence.Traders is not { UniqueTradersH1: > 0 } traders || traders.TradesH1 < thresholds.MinTradesH1)
        {
            return null;
        }

        var perTrader = (decimal)traders.TradesH1 / traders.UniqueTradersH1;
        return perTrader < thresholds.TradesPerTrader
            ? null
            : new Flag("repeat-traders", "Few wallets, many trades",
                $"{perTrader:0.0} trades per trader in the last hour", thresholds.RepeatTradersWeight);
    }
}

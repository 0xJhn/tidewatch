namespace TideWatch.Trust.Domain.Flags;

public sealed class BalancedTradesFlag(FlagThresholds thresholds) : IVolumeFlag
{
    public Flag? Check(Evidence evidence)
    {
        var (buys, sells) = (evidence.Market.BuysH1, evidence.Market.SellsH1);
        var trades = buys + sells;
        if (trades < thresholds.BalancedMinTradesH1 || evidence.Market.VolumeH1 < thresholds.MinVolumeH1)
        {
            return null;
        }

        var buyPercent = 100m * buys / trades;
        return Math.Abs(buyPercent - 50) > thresholds.BalancedWithinPoints
            ? null
            : new Flag("balanced-trades", "Buys and sells nearly equal",
                $"{buys:N0} buys and {sells:N0} sells in the last hour ({buyPercent:0.0}% buys)",
                thresholds.BalancedTradesWeight);
    }
}

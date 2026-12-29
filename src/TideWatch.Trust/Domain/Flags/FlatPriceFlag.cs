namespace TideWatch.Trust.Domain.Flags;

public sealed class FlatPriceFlag(FlagThresholds thresholds) : IVolumeFlag
{
    public Flag? Check(Evidence evidence)
    {
        var market = evidence.Market;
        if (market.LiquidityUsd is not > 0
            || market.PriceChangeH1 is not { } change
            || market.VolumeH1 < thresholds.MinVolumeH1)
        {
            return null;
        }

        var isBusy = market.VolumeH1 / market.LiquidityUsd.Value >= thresholds.FlatPriceVolumeToLiquidity;
        return isBusy && Math.Abs(change) <= thresholds.FlatPricePercent
            ? new Flag("flat-price", "Busy trading, flat price",
                $"${market.VolumeH1:N0} traded in the last hour but the price moved {change:0.0#}%",
                thresholds.FlatPriceWeight)
            : null;
    }
}

namespace TideWatch.Trust.Domain.Flags;

/// <summary>Leaves emptied pools to <see cref="EmptyPoolFlag"/>, so one fact never counts as two clues.</summary>
public sealed class ThinLiquidityFlag(FlagThresholds thresholds) : IVolumeFlag
{
    public Flag? Check(Evidence evidence)
    {
        var market = evidence.Market;
        if (market.LiquidityUsd is not > 0
            || market.LiquidityUsd < thresholds.EmptyPoolBelowUsd
            || market.VolumeH1 < thresholds.MinVolumeH1)
        {
            return null;
        }

        var ratio = market.VolumeH1 / market.LiquidityUsd.Value;
        return ratio < thresholds.VolumeToLiquidity
            ? null
            : new Flag("thin-liquidity", "Far more volume than liquidity",
                $"${market.VolumeH1:N0} traded in the last hour on ${market.LiquidityUsd:N0} of liquidity ({ratio:0.0}x)",
                ratio < thresholds.ExtremeVolumeToLiquidity
                    ? thresholds.ThinLiquidityWeight
                    : thresholds.ExtremeThinLiquidityWeight);
    }
}

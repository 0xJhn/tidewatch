namespace TideWatch.Trust.Domain.Flags;

/// <summary>
/// The money was taken out of the pool, so whatever was traded, nobody can sell any more.
/// Unknown liquidity is no clue: coins still in pump.fun's launch phase never report it.
/// </summary>
public sealed class EmptyPoolFlag(FlagThresholds thresholds) : IVolumeFlag
{
    public Flag? Check(Evidence evidence)
    {
        var market = evidence.Market;
        return market.LiquidityUsd < thresholds.EmptyPoolBelowUsd && market.VolumeH1 >= thresholds.MinVolumeH1
            ? new Flag("empty-pool", "The pool is empty",
                $"${market.VolumeH1:N0} traded in the last hour, but only ${market.LiquidityUsd:N0} is left in the pool",
                thresholds.EmptyPoolWeight)
            : null;
    }
}

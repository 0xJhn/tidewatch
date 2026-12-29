namespace TideWatch.Trust.Domain.Flags;

public sealed class WashTradingFlag(FlagThresholds thresholds) : IVolumeFlag
{
    public Flag? Check(Evidence evidence) => evidence.Wash is { IsWashTraded: true }
        ? new Flag("wash-trading", "Wash trading", "GMGN marks this volume as faked", thresholds.WashTradingWeight)
        : null;
}

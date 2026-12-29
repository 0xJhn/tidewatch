namespace TideWatch.Trust.Domain.Flags;

public sealed class LinkedInsidersFlag(FlagThresholds thresholds) : IVolumeFlag
{
    public Flag? Check(Evidence evidence)
    {
        if (evidence.Insiders is not { LinkedWallets: { } linked, TotalHolders: > 0 and var holders }
            || linked < thresholds.MinLinkedWallets
            || evidence.Market.VolumeH1 < thresholds.MinVolumeH1)
        {
            return null;
        }

        var percent = 100m * linked / holders;
        return percent < thresholds.LinkedWalletsPercent
            ? null
            : new Flag("linked-insiders", "Linked insider wallets",
                $"{linked:N0} linked wallets among {holders:N0} holders ({percent:0.0}%)",
                thresholds.LinkedInsidersWeight);
    }
}

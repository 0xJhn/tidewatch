namespace TideWatch.Trust.Domain;

/// <summary>Turns flags into a level. High always needs at least two clues, whatever the weights say.</summary>
public sealed class SuspicionPolicy(FlagThresholds thresholds)
{
    public Suspicion Judge(IReadOnlyCollection<Flag> flags)
    {
        var weight = flags.Sum(f => f.Weight);
        if (weight >= thresholds.HighFrom && flags.Count > 1)
        {
            return Suspicion.High;
        }

        return weight >= thresholds.MediumFrom ? Suspicion.Medium : Suspicion.Low;
    }

    /// <summary>The part of the token's volume worth counting.</summary>
    public static decimal TrustedShare(Suspicion suspicion) => suspicion switch
    {
        Suspicion.Low => 1m,
        Suspicion.Medium => 0.5m,
        _ => 0m,
    };
}

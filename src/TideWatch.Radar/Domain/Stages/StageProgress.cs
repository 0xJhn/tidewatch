namespace TideWatch.Radar.Domain.Stages;

/// <summary>
/// Follows a theme's stage from snapshot to snapshot. A stage only settles when two snapshots in a row agree,
/// so a number that hovers around a threshold does not raise a signal every minute.
/// </summary>
/// <param name="Observed">What the latest snapshot says.</param>
/// <param name="Settled">The last stage that held.</param>
/// <param name="ChangedFrom">The previous settled stage when it just changed: that is a signal.</param>
public sealed record StageProgress(
    Stage Observed, Stage Settled, DateTimeOffset TrackedSince, Stage? ChangedFrom = null)
{
    /// <summary>A new theme's tokens, volumes and trust scores trickle in. Those first moves mean nothing.</summary>
    public static readonly TimeSpan WarmUp = TimeSpan.FromMinutes(10);

    public static StageProgress Start(Stage observed, DateTimeOffset at) => new(observed, observed, at);

    public StageProgress Next(Stage observed, DateTimeOffset at)
    {
        if (at - TrackedSince < WarmUp)
        {
            return new(observed, observed, TrackedSince);
        }

        var changed = observed == Observed && observed != Settled;
        return changed
            ? new(observed, observed, TrackedSince, Settled)
            : new(observed, Settled, TrackedSince);
    }
}

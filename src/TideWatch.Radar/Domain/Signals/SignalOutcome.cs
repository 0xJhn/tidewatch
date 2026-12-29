namespace TideWatch.Radar.Domain.Signals;

/// <summary>What prices did some hours after a signal.</summary>
public sealed class SignalOutcome(int horizonHours, DateTimeOffset dueAt)
{
    /// <summary>After an outage, a much later price would answer a different question.</summary>
    private static readonly TimeSpan MaxDelay = TimeSpan.FromMinutes(10);

    public int HorizonHours { get; private set; } = horizonHours;
    public DateTimeOffset DueAt { get; private set; } = dueAt;
    public DateTimeOffset? ClosedAt { get; private set; }

    /// <summary>In percent. Null when still open, or when too few prices were left to tell.</summary>
    public double? MedianPriceChange { get; private set; }

    public double? LeaderMedianPriceChange { get; private set; }

    public void Close(DateTimeOffset at, double? medianPriceChange, double? leaderMedianPriceChange)
    {
        ClosedAt = at;
        if (at - DueAt <= MaxDelay)
        {
            MedianPriceChange = medianPriceChange;
            LeaderMedianPriceChange = leaderMedianPriceChange;
        }
    }
}

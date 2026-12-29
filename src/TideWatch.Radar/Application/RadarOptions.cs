namespace TideWatch.Radar.Application;

public sealed class RadarOptions
{
    public const string Section = "Radar";

    /// <summary>How often the radar records a snapshot, if anything changed.</summary>
    public TimeSpan SnapshotInterval { get; init; } = TimeSpan.FromMinutes(1);
}

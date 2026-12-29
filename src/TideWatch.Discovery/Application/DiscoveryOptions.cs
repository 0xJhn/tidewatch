namespace TideWatch.Discovery.Application;

public sealed class DiscoveryOptions
{
    public const string Section = "Discovery";

    /// <summary>Turn off to run an instance that only serves the API. Only one instance should run the jobs.</summary>
    public bool RunJobs { get; init; } = true;

    /// <summary>Coins that traded less than this in a day are not worth following. Zero tracks everything.</summary>
    public decimal MinVolumeH24 { get; init; }
    public int MaxTracked { get; init; } = 1000;
    public TimeSpan ProfilesInterval { get; init; } = TimeSpan.FromMinutes(1);
    public TimeSpan MetasInterval { get; init; } = TimeSpan.FromMinutes(30);
    public TimeSpan BusiestInterval { get; init; } = TimeSpan.FromMinutes(10);
    public TimeSpan RefreshInterval { get; init; } = TimeSpan.FromMinutes(5);
    public TimeSpan SnapshotRetention { get; init; } = TimeSpan.FromHours(24);
}

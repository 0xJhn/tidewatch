using TideWatch.Radar.Domain.Signals;
using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Application;

public interface ISnapshotStore
{
    /// <summary>Null when nothing was recorded yet.</summary>
    Task<PreviousMoment?> GetPreviousAsync(CancellationToken cancellationToken);

    Task<ILookup<string, VolumePoint>> GetVolumesBySlugAsync(DateTimeOffset since, CancellationToken cancellationToken);

    Task SaveAsync(RadarMoment moment, IReadOnlyCollection<Signal> signals, CancellationToken cancellationToken);

    Task DeleteExpiredAsync(DateTimeOffset at, CancellationToken cancellationToken);
}

public sealed record PreviousMoment(DateTimeOffset At, IReadOnlyDictionary<string, StageProgress> ProgressBySlug);

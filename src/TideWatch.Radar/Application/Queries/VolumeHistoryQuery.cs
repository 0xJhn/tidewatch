using Microsoft.EntityFrameworkCore;

namespace TideWatch.Radar.Application.Queries;

/// <summary>The whole market's volume over time. Recorded moments are thinned out with age, so this stays small.</summary>
public sealed class VolumeHistoryQuery(IRadarRecords records)
{
    public async Task<IReadOnlyList<VolumeSample>> GetAsync(
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        await records.Moments
            .Where(m => m.At >= from && m.At <= to)
            .OrderBy(m => m.At)
            .Select(m => new VolumeSample(m.At, m.RawVolumeH1, m.TrustedVolumeH1))
            .ToListAsync(cancellationToken);
}

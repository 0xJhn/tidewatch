using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Domain.Stages;

namespace TideWatch.Radar.Application.Queries;

public sealed class RadarQuery(IRadarRecords records, SparklineQuery sparklines, TimeProvider clock)
{
    /// <param name="at">Null for the latest, otherwise the last recorded moment at or before it.</param>
    public async Task<RadarView> GetAsync(DateTimeOffset? at, CancellationToken cancellationToken)
    {
        var asked = at ?? clock.GetUtcNow();
        var moment = await records.Moments
            .Where(m => m.At <= asked)
            .OrderByDescending(m => m.At)
            .Select(m => new { m.At, m.TokensTracked, m.RawVolumeH1, m.TrustedVolumeH1 })
            .FirstOrDefaultAsync(cancellationToken);
        if (moment is null)
        {
            return new RadarView(asked, at is null, 0, 0, 0, []);
        }

        var rows = await records.ThemeSnapshots
            .Where(t => t.At == moment.At)
            .Select(ThemeRowProjection.FromSnapshot)
            .ToListAsync(cancellationToken);
        var lines = await sparklines.GetAsync(moment.At, slug: null, cancellationToken);

        var ranked = rows
            .Select(row => row with { Sparkline = lines[row.Slug] })
            .OrderBy(row => row.Stage.Rank())
            .ThenByDescending(row => row.Growth)
            .ThenByDescending(row => row.TrustedVolumeH1)
            .ToList();
        return new RadarView(
            moment.At, at is null, moment.TokensTracked, moment.RawVolumeH1, moment.TrustedVolumeH1, ranked);
    }
}

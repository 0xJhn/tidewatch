using Microsoft.EntityFrameworkCore;

namespace TideWatch.Radar.Application.Queries;

public sealed class TimelineQuery(IRadarRecords records)
{
    public async Task<Timeline> GetAsync(CancellationToken cancellationToken)
    {
        var moments = records.Moments.Select(m => (DateTimeOffset?)m.At);
        return new Timeline(
            await moments.OrderBy(at => at).FirstOrDefaultAsync(cancellationToken),
            await moments.OrderByDescending(at => at).FirstOrDefaultAsync(cancellationToken),
            await moments.CountAsync(cancellationToken));
    }
}

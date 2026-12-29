using Microsoft.EntityFrameworkCore;

namespace TideWatch.Radar.Application.Queries;

public sealed class SignalsQuery(IRadarRecords records)
{
    public async Task<Page<SignalView>> GetAsync(int skip, int take, CancellationToken cancellationToken)
    {
        var signals = await records.Signals
            
            .Include(s => s.Outcomes)
            .OrderByDescending(s => s.At)
            .ThenByDescending(s => s.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        var total = await records.Signals.CountAsync(cancellationToken);
        return new Page<SignalView>([.. signals.Select(SignalView.Of)], total);
    }
}

using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Application;
using TideWatch.Radar.Domain.Signals;

namespace TideWatch.Radar.Infrastructure;

public sealed class SignalStore(RadarDbContext context) : ISignalStore
{
    public async Task<IReadOnlyList<Signal>> GetDueAsync(DateTimeOffset at, CancellationToken cancellationToken) =>
        await context.Signals
            .Include(s => s.Outcomes)
            .Where(s => s.Outcomes.Any(o => o.ClosedAt == null && o.DueAt <= at))
            .ToListAsync(cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}

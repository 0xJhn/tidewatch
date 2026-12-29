using Microsoft.EntityFrameworkCore;
using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Alerts;

namespace TideWatch.Flow.Infrastructure.Storage;

public sealed class AlertStore(FlowDbContext context) : IAlertStore
{
    public async Task<IReadOnlyList<FlowAlert>> GetSinceAsync(DateTimeOffset since, CancellationToken cancellationToken) =>
        await context.Alerts.AsNoTracking().Where(a => a.At > since).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FlowAlert>> GetDueAsync(DateTimeOffset now, int most, CancellationToken cancellationToken) =>
        await context.Alerts.AsNoTracking()
            .Where(a => a.NextGradeAt != null && a.NextGradeAt <= now)
            .OrderBy(a => a.NextGradeAt).Take(most).ToListAsync(cancellationToken);

    public async Task AddAsync(IReadOnlyCollection<FlowAlert> alerts, CancellationToken cancellationToken)
    {
        context.Alerts.AddRange(alerts);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(FlowAlert alert, CancellationToken cancellationToken)
    {
        context.Alerts.Update(alert);
        await context.SaveChangesAsync(cancellationToken);
    }
}

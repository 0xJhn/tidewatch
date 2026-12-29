using Microsoft.EntityFrameworkCore;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Domain;
using TideWatch.ServiceDefaults.Persistence;

namespace TideWatch.Discovery.Infrastructure;

internal sealed class TokenStore(DiscoveryDbContext context, IEventOutbox<DiscoveryDbContext> outbox) : ITokenStore
{
    public async Task<IReadOnlyList<Token>> GetAllAsync(CancellationToken cancellationToken) =>
        await context.Tokens.ToListAsync(cancellationToken);

    public void Add(Token token) => context.Tokens.Add(token);

    public void Remove(Token token) => context.Tokens.Remove(token);

    public void AddSnapshots(IEnumerable<MarketSnapshot> snapshots) => context.Snapshots.AddRange(snapshots);

    public async Task RemoveSnapshotsBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) =>
        context.Snapshots.RemoveRange(
            await context.Snapshots.Where(s => s.TakenAt < cutoff).ToListAsync(cancellationToken));

    public Task SaveAsync(IEnumerable<object> events, CancellationToken cancellationToken) =>
        outbox.SaveAndPublishAsync(events, cancellationToken);
}

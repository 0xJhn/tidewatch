using Microsoft.EntityFrameworkCore;
using TideWatch.ServiceDefaults.Persistence;
using TideWatch.Trust.Application;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Infrastructure;

public sealed class TrustStore(TrustDbContext context, IEventOutbox<TrustDbContext> outbox) : ITrustStore
{
    public Task<Dictionary<string, TokenTrust>> FindAsync(
        IReadOnlyCollection<string> addresses, CancellationToken cancellationToken) =>
        context.Tokens
            .Where(t => addresses.Contains(t.TokenAddress))
            .ToDictionaryAsync(t => t.TokenAddress, cancellationToken);

    public void Add(TokenTrust token) => context.Tokens.Add(token);

    public Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken) =>
        outbox.SaveAndPublishAsync(events, cancellationToken);
}

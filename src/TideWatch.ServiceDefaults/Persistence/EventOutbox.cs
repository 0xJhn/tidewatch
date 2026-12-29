using Microsoft.EntityFrameworkCore;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Runtime;

namespace TideWatch.ServiceDefaults.Persistence;

/// <summary>Saves a service's changes and sends the events that describe them.</summary>
public interface IEventOutbox<TContext> where TContext : DbContext
{
    Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken);
}

/// <summary>In-memory mode: save, then publish. A crash in between loses the event.</summary>
internal sealed class DirectEventOutbox<TContext>(TContext context, IMessageBus bus) : IEventOutbox<TContext>
    where TContext : DbContext
{
    public async Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
        foreach (var message in events)
        {
            await bus.PublishAsync(message);
        }
    }
}

/// <summary>Postgres mode: data and outgoing events commit in one transaction (the outbox pattern).</summary>
internal sealed class TransactionalEventOutbox<TContext>(IDbContextOutbox outbox, TContext context)
    : IEventOutbox<TContext> where TContext : DbContext
{
    public async Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken)
    {
        outbox.Enroll(context);
        foreach (var message in events)
        {
            await outbox.PublishAsync(message);
        }

        // By default Wolverine silently skips every flush after the first in a scope.
        await outbox.SaveChangesAndFlushMessagesAsync(MultiFlushMode.AllowMultiples, cancellationToken);
    }
}

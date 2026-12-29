using TideWatch.Flow.Application;
using TideWatch.Flow.Contracts;
using TideWatch.Flow.Domain.Coins;
using Wolverine;

namespace TideWatch.Flow.Infrastructure;

/// <summary>A lost event doesn't matter here: the next one follows within minutes.</summary>
public sealed class EventSpotlight(IMessageBus bus, TimeProvider clock) : ISpotlight
{
    public Task PublishAsync(IReadOnlyList<SpottedCoin> coins, CancellationToken cancellationToken) =>
        bus.PublishAsync(new CoinsSpotted(
            [.. coins.Select(c => new CoinSpotted(c.Address, c.LogoUrl, c.IsWashTraded))],
            clock.GetUtcNow())).AsTask();
}

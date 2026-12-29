using TideWatch.ServiceDefaults.Solana;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Application;

/// <summary>Asks one source for tokens, starts tracking the new ones and makes room for them.</summary>
public sealed class DiscoverTokens(
    ITokenStore store,
    MarketReader reader,
    CatalogLock catalogLock,
    RunLog log,
    DiscoveryOptions options,
    TimeProvider clock)
{
    public async Task RunAsync(ITokenSource source, CancellationToken cancellationToken)
    {
        var found = 0;
        try
        {
            var candidates = (await source.FindAsync(cancellationToken))
                .Where(c => !MoneyTokens.Contains(c.Address))
                .ToList();
            found = candidates.Count;
            var error = await TrackAsync(candidates, cancellationToken);
            log.SourceRan(source.Name, clock.GetUtcNow(), found, error);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            log.SourceRan(source.Name, clock.GetUtcNow(), found, exception.Message);
            throw;
        }
    }

    private async Task<string?> TrackAsync(
        IReadOnlyList<TokenCandidate> candidates, CancellationToken cancellationToken)
    {
        using var lease = await catalogLock.EnterAsync(cancellationToken);

        var tracked = (await store.GetAllAsync(cancellationToken)).ToDictionary(t => t.Address);
        var enriched = candidates
            .Where(c => tracked.TryGetValue(c.Address, out var token) && token.Enrich(c))
            .Select(c => tracked[c.Address]);
        var announced = enriched.ToHashSet();

        var unknown = candidates.Where(c => !tracked.ContainsKey(c.Address)).DistinctBy(c => c.Address)
            .ToDictionary(c => c.Address);
        var reading = await reader.ReadAsync(unknown.Keys, cancellationToken);
        var newcomers = reading.Batches.SelectMany(b => b.Listings)
            .Where(l => l.Snapshot.VolumeH24 >= options.MinVolumeH24)
            .Select(l => Token.Discover(unknown[l.Snapshot.TokenAddress], l))
            .ToList();

        var now = clock.GetUtcNow();
        var dropped = TrackingLimit.SelectOverflow([.. tracked.Values, .. newcomers], options.MaxTracked, now)
            .ToHashSet();
        foreach (var token in dropped.Where(t => tracked.ContainsKey(t.Address)))
        {
            store.Remove(token);
        }

        var added = newcomers.Where(t => !dropped.Contains(t)).ToDictionary(t => t.Address);
        foreach (var token in added.Values)
        {
            store.Add(token);
        }

        var snapshots = reading.Batches
            .Select(b => b.Listings.Select(l => l.Snapshot).Where(s => added.ContainsKey(s.TokenAddress)).ToList())
            .Where(batch => batch.Count > 0)
            .ToList();
        store.AddSnapshots(snapshots.SelectMany(s => s));

        announced.UnionWith(added.Values);
        announced.ExceptWith(dropped);
        await store.SaveAsync(
            [.. announced.Select(t => Events.Observed(t, now)), .. snapshots.Select(Events.SnapshotsTaken)],
            cancellationToken);
        return reading.Error;
    }
}

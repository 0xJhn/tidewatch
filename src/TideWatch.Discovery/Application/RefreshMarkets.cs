namespace TideWatch.Discovery.Application;

/// <summary>
/// Takes a new snapshot of every tracked token and drops expired ones. It also announces every token again:
/// handlers are idempotent, so a consumer that started late or lost its memory is complete after one refresh.
/// </summary>
public sealed class RefreshMarkets(
    ITokenStore store,
    MarketReader reader,
    CatalogLock catalogLock,
    RunLog log,
    DiscoveryOptions options,
    TimeProvider clock)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            var reading = await RefreshAsync(cancellationToken);
            if (reading.Batches.Count == 0 && reading.Error is not null)
            {
                log.RefreshFailed(reading.Error);
            }
            else
            {
                log.Refreshed(clock.GetUtcNow(), reading.Error);
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            log.RefreshFailed(exception.Message);
            throw;
        }
    }

    private async Task<MarketReading> RefreshAsync(CancellationToken cancellationToken)
    {
        using var lease = await catalogLock.EnterAsync(cancellationToken);

        var tokens = (await store.GetAllAsync(cancellationToken)).ToDictionary(t => t.Address);
        var reading = await reader.ReadAsync(tokens.Keys, cancellationToken);

        foreach (var batch in reading.Batches)
        {
            var listings = batch.Listings.ToDictionary(l => l.Snapshot.TokenAddress);
            foreach (var address in batch.Requested)
            {
                if (listings.TryGetValue(address, out var listing))
                {
                    tokens[address].Update(listing);
                }
                else
                {
                    tokens[address].MarkUnlisted();
                }
            }
        }

        var snapshots = reading.Batches
            .Where(b => b.Listings.Count > 0)
            .Select(b => b.Listings.Select(l => l.Snapshot).ToList())
            .ToList();
        var now = clock.GetUtcNow();
        store.AddSnapshots(snapshots.SelectMany(s => s));
        await store.RemoveSnapshotsBeforeAsync(now - options.SnapshotRetention, cancellationToken);
        await store.SaveAsync(
            [.. tokens.Values.Select(t => Events.Observed(t, now)), .. snapshots.Select(Events.SnapshotsTaken)],
            cancellationToken);
        return reading;
    }
}

namespace TideWatch.Discovery.Application;

/// <summary>
/// Lets one job at a time change the tracked tokens, so two sources that find the same token
/// don't both insert it and a refresh never updates a token that was just dropped.
/// </summary>
public sealed class CatalogLock
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken)
    {
        await _semaphore.WaitAsync(cancellationToken);
        return new Lease(_semaphore);
    }

    private sealed class Lease(SemaphoreSlim semaphore) : IDisposable
    {
        public void Dispose() => semaphore.Release();
    }
}

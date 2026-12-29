using Microsoft.Extensions.Caching.Memory;
using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Coins;

namespace TideWatch.Flow.Infrastructure;

/// <summary>Several screens (and Claude) ask for the same coin within moments. Only the first one costs budget.</summary>
public sealed class CachedCoins(ICoinSource coins, ICandleSource candles, IMemoryCache cache) : ICoinSource, ICandleSource
{
    private static readonly TimeSpan Short = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(10);

    public Task<Coin?> FindAsync(string address, CancellationToken cancellationToken) =>
        RememberAsync($"coin:{address}", Short, () => coins.FindAsync(address, cancellationToken));

    public Task<IReadOnlyList<CoinWallet>> GetWalletsAsync(string address, WalletGroup group, CancellationToken cancellationToken) =>
        RememberAsync($"wallets:{address}:{group}", Short * 3, () => coins.GetWalletsAsync(address, group, cancellationToken));

    public Task<CreatorRecord> GetCreatorAsync(string wallet, CancellationToken cancellationToken) =>
        RememberAsync($"creator:{wallet}", Long, () => coins.GetCreatorAsync(wallet, cancellationToken));

    /// <summary>The window slides with the clock, so it is rounded to half minutes.</summary>
    public Task<IReadOnlyList<Candle>> GetCandlesAsync(
        string address, CandleSize size, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken) =>
        RememberAsync($"candles:{address}:{size}:{from.ToUnixTimeSeconds() / 30}:{to.ToUnixTimeSeconds() / 30}", Short, () => candles.GetCandlesAsync(address, size, from, to, cancellationToken));

    private async Task<T> RememberAsync<T>(string key, TimeSpan time, Func<Task<T>> ask)
    {
        if (cache.TryGetValue(key, out T? known))
        {
            return known!;
        }

        return cache.Set(key, await ask(), time);
    }
}

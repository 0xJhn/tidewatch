using TideWatch.Flow.Domain.Alerts;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Narratives;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application;

/// <summary>What has to survive between requests: the tape, the wallets on it, the alerts and the themes.</summary>
public interface ITapeStore
{
    Task<IReadOnlyList<Trade>> GetTradesAsync(DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Adds the trades that are new and brings the wallets behind them up to date.</summary>
    /// <returns>How many trades were new.</returns>
    Task<int> AddAsync(IReadOnlyList<WatchedTrade> trades, CancellationToken cancellationToken);

    Task RemoveTradesBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);
}

public interface ITraderStore
{
    Task<IReadOnlyList<Trader>> GetActiveAsync(DateTimeOffset since, CancellationToken cancellationToken);

    Task<Trader?> FindAsync(string wallet, CancellationToken cancellationToken);

    Task SaveStatsAsync(string wallet, TraderStats? stats, DateTimeOffset at, CancellationToken cancellationToken);
}

public interface IAlertStore
{
    Task<IReadOnlyList<FlowAlert>> GetSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);

    Task<IReadOnlyList<FlowAlert>> GetDueAsync(DateTimeOffset now, int most, CancellationToken cancellationToken);

    Task AddAsync(IReadOnlyCollection<FlowAlert> alerts, CancellationToken cancellationToken);

    Task UpdateAsync(FlowAlert alert, CancellationToken cancellationToken);
}

public interface IThemeStore
{
    Task<IReadOnlyDictionary<string, ThemeLabel>> GetAllAsync(CancellationToken cancellationToken);

    Task AssignAsync(string coin, string slug, string name, string? icon, DateTimeOffset at, CancellationToken cancellationToken);
}

/// <summary>Tells the other services which coins deserve their attention.</summary>
public interface ISpotlight
{
    Task PublishAsync(IReadOnlyList<SpottedCoin> coins, CancellationToken cancellationToken);
}

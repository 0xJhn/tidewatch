using TideWatch.Flow.Domain.Calls;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Narratives;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application;

public sealed record WatchedTrade(Trade Trade, TraderIdentity Trader);

/// <summary>The latest trades of the wallets GMGN calls smart money or KOLs.</summary>
public interface ITradeSource
{
    Task<IReadOnlyList<WatchedTrade>> GetLatestAsync(WalletKind kind, CancellationToken cancellationToken);
}

public sealed record LaunchBoards(
    IReadOnlyList<Coin> New, IReadOnlyList<Coin> Graduating, IReadOnlyList<Coin> Graduated, IReadOnlyList<Launch> Launches);

/// <summary>Ready-made lists of coins.</summary>
public interface IBoardSource
{
    Task<IReadOnlyList<Coin>> GetTrendingAsync(string window, CancellationToken cancellationToken);

    Task<IReadOnlyList<Coin>> GetSearchedAsync(CancellationToken cancellationToken);

    Task<LaunchBoards> GetLaunchesAsync(CancellationToken cancellationToken);
}

public interface ISignalSource
{
    Task<IReadOnlyList<MarketSignal>> GetSignalsAsync(CancellationToken cancellationToken);
}

public interface ICallSource
{
    Task<IReadOnlyList<CoinCall>> GetCallsAsync(CancellationToken cancellationToken);
}

public interface ITraderStatsSource
{
    /// <returns>Null when GMGN knows nothing about this wallet.</returns>
    Task<TraderStats?> GetStatsAsync(string wallet, CancellationToken cancellationToken);
}

public interface ICandleSource
{
    Task<IReadOnlyList<Candle>> GetCandlesAsync(
        string address, CandleSize size, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
}

/// <summary>Everything about one coin, asked for when someone opens it.</summary>
public interface ICoinSource
{
    Task<Coin?> FindAsync(string address, CancellationToken cancellationToken);

    Task<IReadOnlyList<CoinWallet>> GetWalletsAsync(string address, WalletGroup group, CancellationToken cancellationToken);

    Task<CreatorRecord> GetCreatorAsync(string wallet, CancellationToken cancellationToken);
}

public enum WalletGroup
{
    Smart,
    Kol,
    Winners,
    Holders,
}

public enum CandleSize
{
    OneMinute,
    FiveMinutes,
    FifteenMinutes,
    OneHour,
    FourHours,
}

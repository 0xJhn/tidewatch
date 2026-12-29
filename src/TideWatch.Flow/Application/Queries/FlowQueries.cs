using TideWatch.Flow.Domain.Alerts;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Narratives;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application.Queries;

public sealed record TapeRow(Trade Trade, TraderTag Trader, CoinVerdict Verdict);

/// <param name="Kind">Null for a wallet TideWatch does not watch.</param>
public sealed record TraderTag(string Wallet, string? Name, string? XHandle, string? AvatarUrl, WalletKind? Kind);

/// <summary>What the watched wallets are doing right now.</summary>
public sealed class TapeQueries(
    ITapeStore tape, ITraderStore traders, FlowReader reader, CoinInspector inspector, LiveBoards boards, TimeProvider clock)
{
    private static readonly TimeSpan TapeWindow = TimeSpan.FromHours(6);

    public async Task<IReadOnlyList<TapeRow>> GetTapeAsync(
        WalletKind? kind, TradeSide? side, int take, CancellationToken cancellationToken)
    {
        var since = clock.GetUtcNow() - TapeWindow;
        var known = (await traders.GetActiveAsync(since, cancellationToken)).ToDictionary(t => t.Wallet);
        var coins = boards.All();
        return
        [
            .. (await tape.GetTradesAsync(since, cancellationToken))
                .Where(t => (kind is null || t.Kind == kind) && (side is null || t.Side == side))
                .OrderByDescending(t => t.At).Take(take)
                .Select(t => new TapeRow(t, TagOf(t, known.GetValueOrDefault(t.Wallet)), VerdictOn(t.CoinAddress, coins))),
        ];
    }

    /// <summary>One row per coin, the most crowded first.</summary>
    public async Task<IReadOnlyList<SetupRow>> GetSetupsAsync(int minutes, CancellationToken cancellationToken)
    {
        var coins = boards.All();
        return
        [
            .. CoinFlow.From(await tape.GetTradesAsync(clock.GetUtcNow().AddMinutes(-minutes), cancellationToken))
                .Select(reader.Read)
                .Select(r => new SetupRow(r.Flow, r.State, r.Reason, VerdictOn(r.Flow.Address, coins)))
                .OrderByDescending(r => r.Flow.Buyers + r.Flow.Sellers).ThenByDescending(r => r.Flow.LastTradeAt),
        ];
    }

    private CoinVerdict VerdictOn(string address, IReadOnlyDictionary<string, Coin> coins) =>
        coins.TryGetValue(address, out var coin) ? inspector.Inspect(coin).Verdict : CoinVerdict.Unknown;

    private static TraderTag TagOf(Trade trade, Trader? trader) =>
        new(trade.Wallet, trader?.Name, trader?.XHandle, trader?.AvatarUrl, trade.Kind);
}

public sealed record SetupRow(CoinFlow Flow, FlowState State, string Reason, CoinVerdict Verdict);

public sealed class AlertQueries(IAlertStore alerts, TimeProvider clock)
{
    private static readonly TimeSpan Memory = TimeSpan.FromDays(30);

    public async Task<Page<FlowAlert>> GetAsync(int skip, int take, CancellationToken cancellationToken)
    {
        var all = await alerts.GetSinceAsync(clock.GetUtcNow() - Memory, cancellationToken);
        return new([.. all.OrderByDescending(a => a.At).Skip(skip).Take(take)], all.Count);
    }

    public async Task<IReadOnlyList<ScoreLine>> GetScorecardAsync(CancellationToken cancellationToken) =>
        Scorecard.From(await alerts.GetSinceAsync(clock.GetUtcNow() - Memory, cancellationToken));
}

public sealed class NarrativeQueries(
    ITapeStore tape, IThemeStore themes, LiveBoards boards, RecentItems<Launch> launches, TimeProvider clock)
{
    public async Task<IReadOnlyList<Narrative>> GetNarrativesAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return Narratives.Rank(
            await tape.GetTradesAsync(now.AddHours(-2), cancellationToken),
            boards.CoinsOf(LiveBoards.Hour), await themes.GetAllAsync(cancellationToken), now);
    }

    public IReadOnlyList<WordWave> GetWords() => WordWaves.Find(launches.Newest(), clock.GetUtcNow());
}

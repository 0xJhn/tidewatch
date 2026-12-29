using TideWatch.Flow.Domain.Alerts;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Narratives;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application.Queries;

public sealed record ThemeTag(string Slug, string Name, string? Icon);

/// <summary>A coin with everything TideWatch adds: the verdict, its theme and what the watched wallets do.</summary>
public sealed record CoinCard(Coin Coin, Inspection Inspection, ThemeTag? Theme, FlowReading? Flow);

public sealed record CoinBoard(DateTimeOffset? AsOf, IReadOnlyList<CoinCard> Coins);

/// <summary>Adds what TideWatch knows itself to coins that came from GMGN.</summary>
public sealed class CoinCards(CoinInspector inspector, FlowReader reader, ITapeStore tape, IThemeStore themes, TimeProvider clock)
{
    public static readonly TimeSpan Window = TimeSpan.FromHours(1);

    public async Task<IReadOnlyList<CoinCard>> DealAsync(IReadOnlyList<Coin> coins, CancellationToken cancellationToken)
    {
        var labels = await themes.GetAllAsync(cancellationToken);
        var flows = CoinFlow.From(await tape.GetTradesAsync(clock.GetUtcNow() - Window, cancellationToken))
            .ToDictionary(f => f.Address);
        return
        [
            .. coins.Select(c => new CoinCard(c, inspector.Inspect(c), TagOf(labels.GetValueOrDefault(c.Address)),
                flows.TryGetValue(c.Address, out var flow) ? reader.Read(flow) : null)),
        ];
    }

    internal static ThemeTag? TagOf(ThemeLabel? label) =>
        label is null || label.Slug == ThemeLabel.Unsorted ? null : new(label.Slug, label.Name, label.Icon);
}

public sealed class CoinBoardQueries(LiveBoards boards, CoinCards cards)
{
    public async Task<CoinBoard> GetAsync(string name, CancellationToken cancellationToken)
    {
        var board = boards.Find(name);
        return new(board?.At, await cards.DealAsync(board?.Coins ?? [], cancellationToken));
    }
}

public sealed record CoinDossier(
    CoinCard Card, IReadOnlyList<Trade> Trades, IReadOnlyList<FlowAlert> Alerts);

public sealed class CoinDossierQueries(
    ICoinSource source, LiveBoards boards, CoinCards cards, ITapeStore tape, IAlertStore alerts, TimeProvider clock)
{
    private static readonly TimeSpan Memory = TimeSpan.FromHours(48);
    private const int TradesShown = 100;

    public async Task<CoinDossier?> FindAsync(string address, CancellationToken cancellationToken)
    {
        if (await source.FindAsync(address, cancellationToken) is not { } coin)
        {
            return null;
        }

        var since = clock.GetUtcNow() - Memory;
        var trades = (await tape.GetTradesAsync(since, cancellationToken)).Where(t => t.CoinAddress == address);
        var raised = (await alerts.GetSinceAsync(since, cancellationToken)).Where(a => a.CoinAddress == address);
        return new(
            (await cards.DealAsync([coin.WithGapsFrom(boards.All().GetValueOrDefault(address))], cancellationToken))[0],
            [.. trades.OrderByDescending(t => t.At).Take(TradesShown)],
            [.. raised.OrderByDescending(a => a.At)]);
    }

    /// <summary>The coins that could be found, in the order asked for.</summary>
    public async Task<IReadOnlyList<CoinCard>> WatchAsync(IReadOnlyList<string> addresses, CancellationToken cancellationToken)
    {
        var listed = boards.All();
        var coins = new List<Coin>();
        foreach (var address in addresses)
        {
            if (await source.FindAsync(address, cancellationToken) is { } coin)
            {
                coins.Add(coin.WithGapsFrom(listed.GetValueOrDefault(address)));
            }
        }

        return await cards.DealAsync(coins, cancellationToken);
    }
}

public sealed record CoinChart(IReadOnlyList<Candle> Candles, ChartReading? Reading);

public sealed class ChartQueries(ICandleSource source, TimeProvider clock)
{
    private const int CandlesShown = 150;

    public async Task<CoinChart> GetAsync(string address, CandleSize size, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var candles = await source.GetCandlesAsync(address, size, now - LengthOf(size) * CandlesShown, now, cancellationToken);
        return new(candles, ChartReader.Read(candles));
    }

    private static TimeSpan LengthOf(CandleSize size) => size switch
    {
        CandleSize.OneMinute => TimeSpan.FromMinutes(1),
        CandleSize.FiveMinutes => TimeSpan.FromMinutes(5),
        CandleSize.FifteenMinutes => TimeSpan.FromMinutes(15),
        CandleSize.OneHour => TimeSpan.FromHours(1),
        _ => TimeSpan.FromHours(4),
    };
}

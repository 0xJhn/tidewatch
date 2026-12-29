using TideWatch.Flow.Domain.Alerts;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application.Feeds;

/// <summary>Raises an alert when a coin enters a telling situation.</summary>
public sealed class AlertFeed(
    ITapeStore tape, IAlertStore alerts, FlowReader reader, LiveBoards boards, Random random, TimeProvider clock) : IFeed
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(30);

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var readings = CoinFlow.From(await tape.GetTradesAsync(now - Window, cancellationToken)).Select(reader.Read);
        var recent = await alerts.GetSinceAsync(now - AlertPolicy.Memory, cancellationToken);
        var news = AlertPolicy.SelectNews(readings, recent)
            .Select(r => new FlowAlert(
                Guid.NewGuid(), now, r.Flow.Address, r.Flow.Symbol, r.Flow.LogoUrl, r.State, r.Reason,
                r.Flow.LastPriceUsd, r.Flow.MarketCapUsd, PickControl(r.Flow.Address)))
            .ToList();
        await alerts.AddAsync(news, cancellationToken);
        return news.Count;
    }

    /// <summary>A random other trending coin. Without it, a rising market would make every alert look clever.</summary>
    private string? PickControl(string alerted)
    {
        var others = boards.CoinsOf(LiveBoards.Hour).Where(c => c.Address != alerted).ToList();
        return others.Count == 0 ? null : others[random.Next(others.Count)].Address;
    }
}

/// <summary>Looks up what the price really did after an alert.</summary>
public sealed class GradeFeed(IAlertStore alerts, ICandleSource candles, TimeProvider clock) : IFeed
{
    private const int MostPerRun = 5;

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var due = await alerts.GetDueAsync(clock.GetUtcNow(), MostPerRun, cancellationToken);
        foreach (var alert in due)
        {
            var until = alert.NextGradeAt!.Value;
            var path = await PathAsync(alert.CoinAddress, alert.At, until, cancellationToken);
            var control = alert.ControlAddress is { } address
                ? await PathAsync(address, alert.At, until, cancellationToken)
                : [];
            alert.Grade(
                Change(alert.PriceUsd, path.LastOrDefault()?.Close),
                Change(alert.PriceUsd, path.Count == 0 ? null : path.Max(c => c.High)),
                Change(control.FirstOrDefault()?.Open, control.LastOrDefault()?.Close));
            await alerts.UpdateAsync(alert, cancellationToken);
        }

        return due.Count;
    }

    private async Task<IReadOnlyList<Candle>> PathAsync(
        string address, DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var size = to - from > TimeSpan.FromHours(2) ? CandleSize.FiveMinutes : CandleSize.OneMinute;
        var path = await candles.GetCandlesAsync(address, size, from, to, cancellationToken);
        return [.. path.Where(c => c.At >= from.AddMinutes(-1) && c.At <= to).OrderBy(c => c.At)];
    }

    private static decimal? Change(decimal? from, decimal? to) =>
        from is > 0 && to is not null ? Math.Round((to.Value / from.Value - 1) * 100, 2) : null;
}

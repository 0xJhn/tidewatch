using TideWatch.Radar.Application.Queries;
using TideWatch.Radar.Domain.Signals;
using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Themes;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Application.Commands;

public sealed record TakeSnapshot(DateTimeOffset At);

/// <summary>Records every theme as it is now, and the signals that follow from it.</summary>
public sealed class TakeSnapshotHandler(
    ITokenStore tokenStore, ISnapshotStore snapshotStore, ThemeCalculator calculator, StageClassifier classifier)
{
    /// <returns>The signals that were raised.</returns>
    public async Task<IReadOnlyList<SignalView>> ExecuteAsync(TakeSnapshot command, CancellationToken cancellationToken)
    {
        var at = command.At;
        var tokens = await tokenStore.GetFreshAsync(at, cancellationToken);
        var themes = await tokenStore.GetThemesAsync(cancellationToken);
        var previous = await snapshotStore.GetPreviousAsync(cancellationToken);
        var volumes = await snapshotStore.GetVolumesBySlugAsync(at - RecordedHistoryBaseline.Lookback, cancellationToken);
        var tokensBySlug = tokens.ToLookup(t => t.ThemeSlug);

        var readings = themes
            .Select(theme => Read(
                theme,
                new ThemeMarket(at, [.. tokensBySlug[theme.Slug]], [.. volumes[theme.Slug]]),
                previous?.ProgressBySlug.GetValueOrDefault(theme.Slug)))
            .ToList();

        var moment = RadarMoment.Record(at, previous?.At, tokens, [.. readings.Select(r => r.Snapshot)]);
        var signals = RaiseSignals(readings, tokensBySlug);
        await snapshotStore.SaveAsync(moment, signals, cancellationToken);
        return [.. signals.Select(SignalView.Of)];
    }

    private ThemeReading Read(Theme theme, ThemeMarket market, StageProgress? previous)
    {
        var numbers = calculator.Calculate(market);
        var verdict = classifier.Classify(numbers);
        var progress = previous?.Next(verdict.Stage, market.At) ?? StageProgress.Start(verdict.Stage, market.At);
        return new(ThemeSnapshot.Take(theme, market, numbers, verdict, progress), progress.ChangedFrom);
    }

    private static List<Signal> RaiseSignals(
        IReadOnlyCollection<ThemeReading> readings, ILookup<string?, TrackedToken> tokensBySlug)
    {
        var leader = readings.MaxBy(r => r.Snapshot.RawVolumeH1)?.Snapshot.Slug;
        return [.. readings
            .Where(r => r.ChangedFrom is not null)
            .Select(r => Signal.Raise(
                r.Snapshot, r.ChangedFrom!.Value, PricesOf(r.Snapshot.Slug), PricesOf(leader)))];

        List<TokenPrice> PricesOf(string? slug) =>
            [.. tokensBySlug[slug].Where(t => t.PriceUsd > 0).Select(t => new TokenPrice(t.Address, t.PriceUsd))];
    }

    private sealed record ThemeReading(ThemeSnapshot Snapshot, Stage? ChangedFrom);
}

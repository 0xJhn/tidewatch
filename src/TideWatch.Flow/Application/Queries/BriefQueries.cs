using TideWatch.Flow.Domain.Alerts;
using TideWatch.Flow.Domain.Narratives;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Application.Queries;

/// <summary>The market on one page: small enough to paste into a chat, complete enough to talk about.</summary>
public sealed record Brief(
    DateTimeOffset AsOf, IReadOnlyList<Narrative> Narratives, IReadOnlyList<WordWave> Words,
    IReadOnlyList<SetupRow> Buying, IReadOnlyList<SetupRow> Leaving,
    IReadOnlyList<TraderRow> EarlyTraders, IReadOnlyList<ScoreLine> Scorecard);

public sealed class BriefQueries(
    NarrativeQueries narratives, TapeQueries tape, TraderQueries traders, AlertQueries alerts, TimeProvider clock)
{
    private const int Shown = 8;

    public async Task<Brief> GetAsync(CancellationToken cancellationToken)
    {
        var setups = await tape.GetSetupsAsync(60, cancellationToken);
        return new(
            clock.GetUtcNow(),
            [.. (await narratives.GetNarrativesAsync(cancellationToken)).Take(Shown)],
            [.. narratives.GetWords().Take(Shown)],
            [.. setups.Where(s => s.State is FlowState.Cluster or FlowState.Hype).Take(Shown)],
            [.. setups.Where(s => s.State is FlowState.Exit or FlowState.Split).Take(Shown)],
            [.. (await traders.GetBoardAsync(cancellationToken)).Where(t => t.Early > 0).Take(Shown)],
            await alerts.GetScorecardAsync(cancellationToken));
    }
}

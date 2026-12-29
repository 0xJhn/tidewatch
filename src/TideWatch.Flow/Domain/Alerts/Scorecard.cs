using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Domain.Alerts;

/// <param name="HitRate">Share of graded alerts that were right.</param>
/// <param name="ControlChange">What random trending coins did at the same time. An alert is only worth something if it beats this.</param>
public sealed record ScoreLine(
    FlowState State, int HorizonMinutes, int Graded, decimal? HitRate, decimal? MedianChange, decimal? MedianPeak, decimal? ControlChange);

public static class Scorecard
{
    public static IReadOnlyList<ScoreLine> From(IEnumerable<FlowAlert> alerts) =>
    [
        .. alerts.SelectMany(a => a.Outcomes.Select(o => (a.State, Outcome: o)))
            .GroupBy(x => (x.State, x.Outcome.HorizonMinutes), x => x.Outcome)
            .OrderBy(g => g.Key.State).ThenBy(g => g.Key.HorizonMinutes)
            .Select(g =>
            {
                var graded = g.Where(o => o.WasRight is not null).ToList();
                return new ScoreLine(g.Key.State, g.Key.HorizonMinutes, graded.Count,
                    graded.Count == 0 ? null : Math.Round((decimal)graded.Count(o => o.WasRight == true) / graded.Count, 3),
                    Middle.Of(g.Select(o => o.Change)), Middle.Of(g.Select(o => o.Peak)), Middle.Of(g.Select(o => o.ControlChange)));
            }),
    ];
}

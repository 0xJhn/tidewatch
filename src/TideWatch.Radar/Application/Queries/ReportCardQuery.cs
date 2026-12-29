using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Domain;
using TideWatch.Radar.Domain.Signals;

namespace TideWatch.Radar.Application.Queries;

public sealed class ReportCardQuery(IRadarRecords records)
{
    public async Task<ReportCard> GetAsync(CancellationToken cancellationToken)
    {
        var outcomes = await records.Signals
            .SelectMany(s => s.Outcomes, (s, o) => new GradedOutcome(
                s.Id, o.HorizonHours, o.ClosedAt == null, o.MedianPriceChange, o.LeaderMedianPriceChange))
            .ToListAsync(cancellationToken);

        var bySignal = outcomes.GroupBy(o => o.SignalId).ToList();
        var graded = bySignal.Count(s => s.Any(o => o.Change is not null));
        var pending = bySignal.Count(s => s.All(o => o.Change is null) && s.Any(o => o.IsOpen));
        return new ReportCard(graded, pending, [.. Signal.HorizonsHours.Select(hours => Score(hours, outcomes))]);
    }

    private static HorizonScore Score(int hours, IEnumerable<GradedOutcome> outcomes)
    {
        var graded = outcomes.Where(o => o.HorizonHours == hours && o.Change is not null).ToList();
        var changes = graded.Select(o => o.Change!.Value).ToList();
        var leaderChanges = graded.Where(o => o.LeaderChange is not null).Select(o => o.LeaderChange!.Value).ToList();
        return new HorizonScore(
            hours,
            changes.Count,
            changes.Count(c => c > 0),
            HitRate(changes),
            changes.Median(),
            HitRate(leaderChanges),
            leaderChanges.Median());
    }

    private static double? HitRate(List<double> changes) =>
        changes.Count == 0 ? null : 100.0 * changes.Count(c => c > 0) / changes.Count;

    private sealed record GradedOutcome(
        Guid SignalId, int HorizonHours, bool IsOpen, double? Change, double? LeaderChange);
}

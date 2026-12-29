using TideWatch.Radar.Application.Commands;
using TideWatch.Radar.Application.Queries;

namespace TideWatch.Radar.Application;

/// <summary>One turn of the radar: record what changed, tell everyone, grade old signals and clean up.</summary>
public sealed class RadarCycle(
    TimeProvider clock,
    ChangeFlag changes,
    TakeSnapshotHandler takeSnapshot,
    GradeSignalsHandler gradeSignals,
    PruneHistoryHandler pruneHistory,
    RadarQuery radar,
    IRadarClient watchers)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        // Whole seconds survive a trip through the database and a browser, so ?at=asOf finds the same moment.
        var now = clock.GetUtcNow();
        var at = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));

        if (changes.TryLower())
        {
            await RecordAsync(at, cancellationToken);
        }

        await gradeSignals.ExecuteAsync(new GradeSignals(at), cancellationToken);
        await pruneHistory.ExecuteAsync(new PruneHistory(at), cancellationToken);
    }

    private async Task RecordAsync(DateTimeOffset at, CancellationToken cancellationToken)
    {
        IReadOnlyList<SignalView> raised;
        try
        {
            raised = await takeSnapshot.ExecuteAsync(new TakeSnapshot(at), cancellationToken);
        }
        catch
        {
            changes.Raise();
            throw;
        }

        await watchers.radarUpdated(await radar.GetAsync(at: null, cancellationToken));
        foreach (var signal in raised)
        {
            await watchers.signalRaised(signal);
        }
    }
}

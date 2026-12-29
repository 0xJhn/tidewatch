namespace TideWatch.Radar.Application.Commands;

public sealed record PruneHistory(DateTimeOffset At);

public sealed class PruneHistoryHandler(ISnapshotStore snapshots)
{
    public Task ExecuteAsync(PruneHistory command, CancellationToken cancellationToken) =>
        snapshots.DeleteExpiredAsync(command.At, cancellationToken);
}

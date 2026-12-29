using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Application;
using TideWatch.Radar.Domain.Signals;
using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Infrastructure;

public sealed class SnapshotStore(RadarDbContext context) : ISnapshotStore
{
    /// <summary>Normally one moment expires per turn. After a long stop the backlog goes in pieces.</summary>
    private const int MaxDeletesPerTurn = 100;

    public async Task<PreviousMoment?> GetPreviousAsync(CancellationToken cancellationToken)
    {
        var latest = await context.Moments
            .OrderByDescending(m => m.At)
            .Select(m => (DateTimeOffset?)m.At)
            .FirstOrDefaultAsync(cancellationToken);
        if (latest is not { } at)
        {
            return null;
        }

        var themes = await context.ThemeSnapshots
            .Where(t => t.At == at)
            .Select(t => new { t.Slug, t.Stage, t.SettledStage, t.TrackedSince })
            .ToListAsync(cancellationToken);
        return new PreviousMoment(at, themes.ToDictionary(
            t => t.Slug, t => new StageProgress(t.Stage, t.SettledStage, t.TrackedSince)));
    }

    public async Task<ILookup<string, VolumePoint>> GetVolumesBySlugAsync(
        DateTimeOffset since, CancellationToken cancellationToken)
    {
        var points = await context.ThemeSnapshots
            .Where(t => t.At > since)
            .Select(t => new { t.Slug, t.At, t.TrustedVolumeH1 })
            .ToListAsync(cancellationToken);
        return points.ToLookup(p => p.Slug, p => new VolumePoint(p.At, p.TrustedVolumeH1));
    }

    public async Task SaveAsync(
        RadarMoment moment, IReadOnlyCollection<Signal> signals, CancellationToken cancellationToken)
    {
        context.Moments.Add(moment);
        context.Signals.AddRange(signals);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteExpiredAsync(DateTimeOffset at, CancellationToken cancellationToken)
    {
        // ExecuteDelete does not exist for the in-memory provider.
        var expired = await context.Moments
            .Include(m => m.Themes)
            .Where(m => m.KeepUntil <= at)
            .OrderBy(m => m.KeepUntil)
            .Take(MaxDeletesPerTurn)
            .ToListAsync(cancellationToken);
        if (expired.Count > 0)
        {
            context.Moments.RemoveRange(expired);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}

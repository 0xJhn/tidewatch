using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Application.Queries;
using TideWatch.Radar.Domain.Signals;
using TideWatch.Radar.Domain.Themes;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Infrastructure;

public sealed class RadarRecords(RadarDbContext context) : IRadarRecords
{
    public IQueryable<TrackedToken> Tokens => context.Tokens.AsNoTracking();
    public IQueryable<RadarMoment> Moments => context.Moments.AsNoTracking();
    public IQueryable<ThemeSnapshot> ThemeSnapshots => context.ThemeSnapshots.AsNoTracking();
    public IQueryable<Signal> Signals => context.Signals.AsNoTracking();
}

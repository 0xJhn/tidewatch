using TideWatch.Radar.Domain.Signals;
using TideWatch.Radar.Domain.Themes;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Application.Queries;

/// <summary>Everything Radar recorded, for reading only. Queries depend on this and never on the database itself.</summary>
public interface IRadarRecords
{
    IQueryable<TrackedToken> Tokens { get; }
    IQueryable<RadarMoment> Moments { get; }
    IQueryable<ThemeSnapshot> ThemeSnapshots { get; }
    IQueryable<Signal> Signals { get; }
}

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TideWatch.Radar.Application.Queries;

namespace TideWatch.Radar.Controllers;

[ApiController]
[Route("api/radar")]
public sealed class RadarController : ControllerBase
{
    [HttpGet]
    public Task<RadarView> GetRadar(
        [FromServices] RadarQuery query, DateTimeOffset? at, CancellationToken cancellationToken) =>
        query.GetAsync(at, cancellationToken);

    [HttpGet("timeline")]
    public Task<Timeline> GetTimeline([FromServices] TimelineQuery query, CancellationToken cancellationToken) =>
        query.GetAsync(cancellationToken);

    [HttpGet("volume")]
    public Task<IReadOnlyList<VolumeSample>> GetVolume(
        [FromServices] VolumeHistoryQuery query,
        [BindRequired] DateTimeOffset from,
        [BindRequired] DateTimeOffset to,
        CancellationToken cancellationToken) =>
        query.GetAsync(from, to, cancellationToken);

    [HttpGet("themes/{slug}")]
    [ProducesResponseType<ThemeDetail>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ThemeDetail>> GetTheme(
        [FromServices] ThemeDetailQuery query,
        string slug,
        DateTimeOffset? at,
        CancellationToken cancellationToken,
        [Range(1, 168)] int hours = 24) =>
        await query.GetAsync(slug, at, hours, cancellationToken) is { } detail ? detail : NotFound();

    [HttpGet("signals")]
    public Task<Page<SignalView>> GetSignals(
        [FromServices] SignalsQuery query,
        CancellationToken cancellationToken,
        [Range(0, int.MaxValue)] int skip = 0,
        [Range(1, 200)] int take = 50) =>
        query.GetAsync(skip, take, cancellationToken);

    [HttpGet("report-card")]
    public Task<ReportCard> GetReportCard([FromServices] ReportCardQuery query, CancellationToken cancellationToken) =>
        query.GetAsync(cancellationToken);
}

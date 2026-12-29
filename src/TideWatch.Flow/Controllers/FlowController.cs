using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TideWatch.Flow.Application;
using TideWatch.Flow.Application.Queries;
using TideWatch.Flow.Domain.Alerts;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Controllers;

public sealed record FlowStatus(SourceHealth Source, IReadOnlyList<FeedRun> Feeds);

/// <summary>What smart money and KOLs are doing.</summary>
[ApiController]
[Route("api/flow")]
public sealed class FlowController(TapeQueries tape, AlertQueries alerts, ISourceHealth health, FeedLog feeds) : ControllerBase
{
    [HttpGet("status")]
    public FlowStatus Status() => new(health.Get(), feeds.Runs);

    /// <summary>Single trades, newest first.</summary>
    [HttpGet("tape")]
    public Task<IReadOnlyList<TapeRow>> Tape(
        CancellationToken cancellationToken, WalletKind? kind = null, TradeSide? side = null, [Range(1, 500)] int take = 100) =>
        tape.GetTapeAsync(kind, side, take, cancellationToken);

    /// <summary>The same trades added up per coin.</summary>
    [HttpGet("setups")]
    public Task<IReadOnlyList<SetupRow>> Setups(CancellationToken cancellationToken, [Range(5, 1440)] int minutes = 60) =>
        tape.GetSetupsAsync(minutes, cancellationToken);

    [HttpGet("alerts")]
    public Task<Page<FlowAlert>> Alerts(
        CancellationToken cancellationToken, [Range(0, int.MaxValue)] int skip = 0, [Range(1, 200)] int take = 50) =>
        alerts.GetAsync(skip, take, cancellationToken);

    /// <summary>How often past alerts were right, next to what random trending coins did.</summary>
    [HttpGet("scorecard")]
    public Task<IReadOnlyList<ScoreLine>> Scores(CancellationToken cancellationToken) => alerts.GetScorecardAsync(cancellationToken);
}

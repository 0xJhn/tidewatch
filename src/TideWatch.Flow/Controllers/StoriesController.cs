using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TideWatch.Flow.Application.Queries;
using TideWatch.Flow.Domain.Calls;
using TideWatch.Flow.Domain.Narratives;

namespace TideWatch.Flow.Controllers;

/// <summary>What the market is talking about.</summary>
[ApiController]
[Route("api/flow")]
public sealed class StoriesController(NarrativeQueries narratives, ChatterQueries chatter, BriefQueries briefs) : ControllerBase
{
    [HttpGet("narratives")]
    public Task<IReadOnlyList<Narrative>> Narratives(CancellationToken cancellationToken) =>
        narratives.GetNarrativesAsync(cancellationToken);

    /// <summary>Words that many different people suddenly launch coins about.</summary>
    [HttpGet("words")]
    public IReadOnlyList<WordWave> Words() => narratives.GetWords();

    [HttpGet("signals")]
    public IReadOnlyList<MarketSignal> Signals(SignalType? type = null, [Range(1, 500)] int take = 100) =>
        chatter.GetSignals(type, take);

    [HttpGet("calls")]
    public IReadOnlyList<CallRow> Calls([Range(1, 500)] int take = 100) => chatter.GetCalls(take);

    /// <summary>Everything above on one page.</summary>
    [HttpGet("brief")]
    public Task<Brief> Brief(CancellationToken cancellationToken) => briefs.GetAsync(cancellationToken);
}

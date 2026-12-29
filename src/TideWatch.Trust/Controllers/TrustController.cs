using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TideWatch.Trust.Application;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Controllers;

[ApiController]
[Route("api/trust")]
public sealed class TrustController(ITrustQueries queries) : ControllerBase
{
    /// <summary>Scores, most suspicious first.</summary>
    [HttpGet]
    public Task<Page<TrustScore>> List(
        CancellationToken cancellationToken,
        Suspicion? suspicion = null,
        [Range(0, int.MaxValue)] int skip = 0,
        [Range(1, 200)] int take = 50) =>
        queries.ListAsync(suspicion, skip, take, cancellationToken);

    [HttpGet("{address}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TrustScore>> Get(string address, CancellationToken cancellationToken) =>
        await queries.FindAsync(address, cancellationToken) is { } score ? score : NotFound();

    [HttpGet("status")]
    public Task<TrustStatus> Status(CancellationToken cancellationToken) => queries.GetStatusAsync(cancellationToken);
}

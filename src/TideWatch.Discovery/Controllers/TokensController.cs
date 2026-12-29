using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TideWatch.Discovery.Application;

namespace TideWatch.Discovery.Controllers;

[ApiController]
[Route("api/tokens")]
public sealed class TokensController(ITokenQueries tokens, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public Task<Page<TokenView>> Search(
        string? search,
        TokenSort sort = TokenSort.VolumeH24,
        bool descending = true,
        [Range(0, int.MaxValue)] int skip = 0,
        [Range(1, 200)] int take = 50,
        CancellationToken cancellationToken = default) =>
        tokens.SearchAsync(search, sort, descending, skip, take, cancellationToken);

    [HttpGet("{address}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TokenView>> Get(string address, CancellationToken cancellationToken) =>
        await tokens.FindAsync(address, cancellationToken) is { } token ? token : NotFound();

    [HttpGet("{address}/snapshots")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SnapshotView>>> GetSnapshots(
        string address, [Range(1, 720)] int hours = 24, CancellationToken cancellationToken = default) =>
        await tokens.GetSnapshotsAsync(address, clock.GetUtcNow().AddHours(-hours), cancellationToken) is { } snapshots
            ? Ok(snapshots)
            : NotFound();
}

using Microsoft.AspNetCore.Mvc;
using TideWatch.Flow.Application.Queries;

namespace TideWatch.Flow.Controllers;

[ApiController]
[Route("api/traders")]
public sealed class TradersController(TraderQueries traders) : ControllerBase
{
    /// <summary>The wallets that traded in the last day, the ones that are early most often first.</summary>
    [HttpGet]
    public Task<IReadOnlyList<TraderRow>> List(CancellationToken cancellationToken) => traders.GetBoardAsync(cancellationToken);

    [HttpGet("{wallet}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TraderProfile>> Get([SolanaAddress] string wallet, CancellationToken cancellationToken) =>
        await traders.FindAsync(wallet, cancellationToken) is { } profile ? profile : NotFound();
}

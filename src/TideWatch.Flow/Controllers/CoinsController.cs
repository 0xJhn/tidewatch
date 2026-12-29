using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TideWatch.Flow.Application;
using TideWatch.Flow.Application.Queries;
using TideWatch.Flow.Domain.Coins;

namespace TideWatch.Flow.Controllers;

[ApiController]
[Route("api/coins")]
public sealed class CoinsController(
    CoinBoardQueries boards, CoinDossierQueries dossiers, ChartQueries charts, ICoinSource source) : ControllerBase
{
    /// <param name="list">5m, 1h, 6h or 24h for the busiest coins, or "searched".</param>
    [HttpGet]
    public Task<CoinBoard> List(
        CancellationToken cancellationToken,
        [AllowedValues("5m", LiveBoards.Hour, "6h", "24h", LiveBoards.Searched)] string list = LiveBoards.Hour) =>
        boards.GetAsync(list, cancellationToken);

    [HttpGet("{address}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CoinDossier>> Get([SolanaAddress] string address, CancellationToken cancellationToken) =>
        await dossiers.FindAsync(address, cancellationToken) is { } dossier ? dossier : NotFound();

    [HttpGet("{address}/chart")]
    public Task<CoinChart> Chart(
        [SolanaAddress] string address, CancellationToken cancellationToken, CandleSize size = CandleSize.FiveMinutes) =>
        charts.GetAsync(address, size, cancellationToken);

    /// <summary>Who is in this coin, and what they made of it.</summary>
    [HttpGet("{address}/wallets")]
    public Task<IReadOnlyList<CoinWallet>> Wallets(
        [SolanaAddress] string address, CancellationToken cancellationToken, WalletGroup group = WalletGroup.Smart) =>
        source.GetWalletsAsync(address, group, cancellationToken);
}

[ApiController]
[Route("api/creators")]
public sealed class CreatorsController(ICoinSource source) : ControllerBase
{
    /// <summary>What became of everything this wallet launched.</summary>
    [HttpGet("{wallet}")]
    public Task<CreatorRecord> Get([SolanaAddress] string wallet, CancellationToken cancellationToken) =>
        source.GetCreatorAsync(wallet, cancellationToken);
}

[ApiController]
[Route("api/launches")]
public sealed class LaunchesController(CoinBoardQueries boards) : ControllerBase
{
    [HttpGet]
    public Task<CoinBoard> List(
        CancellationToken cancellationToken,
        [AllowedValues(LiveBoards.New, LiveBoards.Graduating, LiveBoards.Graduated)] string stage = LiveBoards.Graduating) =>
        boards.GetAsync(stage, cancellationToken);
}

[ApiController]
[Route("api/watchlist")]
public sealed class WatchlistController(CoinDossierQueries dossiers) : ControllerBase
{
    /// <summary>The browser keeps the list. This only fills in what the coins do now.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CoinCard>>> Get(
        [FromQuery, MinLength(1), MaxLength(20)] string[] address, CancellationToken cancellationToken)
    {
        if (!address.All(new SolanaAddressAttribute().IsValid))
        {
            ModelState.AddModelError(nameof(address), "This is not a Solana address.");
            return ValidationProblem();
        }

        return Ok(await dossiers.WatchAsync([.. address.Distinct()], cancellationToken));
    }
}

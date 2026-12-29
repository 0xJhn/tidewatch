using Microsoft.AspNetCore.Mvc;
using TideWatch.Discovery.Application;

namespace TideWatch.Discovery.Controllers;

[ApiController]
[Route("api/discovery")]
public sealed class DiscoveryController(ITokenQueries tokens, RunLog log) : ControllerBase
{
    [HttpGet("status")]
    public async Task<DiscoveryStatusView> GetStatus(CancellationToken cancellationToken) => new(
        await tokens.CountAsync(cancellationToken), log.LastRefreshAt, log.LastRefreshError, log.Sources);
}

using Microsoft.AspNetCore.Mvc;
using TideWatch.Themes.Application;
using TideWatch.Themes.Infrastructure;

namespace TideWatch.Themes.Controllers;

[ApiController]
[Route("api/assignments")]
public sealed class AssignmentsController(ThemeQueries queries, ConflictRetry retry) : ControllerBase
{
    [HttpPut("{address}")]
    public async Task<ActionResult<AssignmentResponse>> Assign(
        string address, AssignThemeRequest request, CancellationToken cancellationToken)
    {
        await retry.RunAsync<ManualAssigner>(a => a.AssignAsync(address, request.ThemeSlug, cancellationToken));
        return await queries.FindAssignmentAsync(address, cancellationToken) is { } assignment ? assignment : NotFound();
    }
}

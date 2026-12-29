using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TideWatch.Themes.Application;
using TideWatch.Themes.Application.Copilot;
using TideWatch.Themes.Infrastructure;

namespace TideWatch.Themes.Controllers;

[ApiController]
[Route("api/themes")]
public sealed class ThemesController(ThemeQueries queries, ConflictRetry retry) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ThemeResponse>> List(CancellationToken cancellationToken) =>
        queries.ListAsync(cancellationToken);

    [HttpGet("{slug}")]
    public async Task<ActionResult<ThemeResponse>> Get(string slug, CancellationToken cancellationToken) =>
        await queries.FindAsync(slug, cancellationToken) is { } theme ? theme : NotFound();

    [HttpPost]
    [ProducesResponseType<ThemeResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateThemeRequest request, CancellationToken cancellationToken)
    {
        await retry.RunAsync<ThemeEditor>(e => e.CreateAsync(request.Slug, request.ToDetails(), cancellationToken));
        return CreatedAtAction(
            nameof(Get), new { slug = request.Slug }, await queries.FindAsync(request.Slug, cancellationToken));
    }

    [HttpPut("{slug}")]
    public async Task<ActionResult<ThemeResponse>> Update(
        string slug, UpdateThemeRequest request, CancellationToken cancellationToken)
    {
        await retry.RunAsync<ThemeEditor>(e => e.UpdateAsync(slug, request.ToDetails(), cancellationToken));
        return await Get(slug, cancellationToken);
    }

    [HttpDelete("{slug}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string slug, CancellationToken cancellationToken)
    {
        await retry.RunAsync<ThemeEditor>(e => e.DeleteAsync(slug, cancellationToken));
        return NoContent();
    }

    [HttpGet("{slug}/tokens")]
    public async Task<ActionResult<Page<AssignmentResponse>>> ListTokens(
        string slug,
        CancellationToken cancellationToken,
        [Range(0, int.MaxValue)] int skip = 0,
        [Range(1, 200)] int take = 50) =>
        await queries.ListTokensAsync(slug, skip, take, cancellationToken) is { } page ? page : NotFound();

    [HttpGet("status")]
    public async Task<StatusResponse> Status(
        [FromServices] IOptions<CopilotOptions> copilot,
        [FromServices] CopilotHealth health,
        [FromServices] TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var (assigned, unsorted) = await queries.CountAsync(cancellationToken);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        return new StatusResponse(assigned, unsorted, new CopilotStatusResponse(
            copilot.Value.Enabled,
            await queries.CountPromptsAsync(today, cancellationToken),
            copilot.Value.DailyPromptLimit,
            health.LastError));
    }
}

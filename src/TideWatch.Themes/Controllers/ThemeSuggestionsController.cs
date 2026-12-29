using Microsoft.AspNetCore.Mvc;
using TideWatch.Themes.Application;
using TideWatch.Themes.Infrastructure;

namespace TideWatch.Themes.Controllers;

[ApiController]
[Route("api/theme-suggestions")]
public sealed class ThemeSuggestionsController(ThemeSuggester suggester, ThemeQueries queries, ConflictRetry retry)
    : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ThemeSuggestion>> List(CancellationToken cancellationToken) =>
        suggester.SuggestAsync(cancellationToken);

    [HttpPost("{word}/accept")]
    [ProducesResponseType<ThemeResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Accept(
        string word, AcceptSuggestionRequest request, CancellationToken cancellationToken)
    {
        var slug = await retry.RunAsync<SuggestionAccepter, string>(
            a => a.AcceptAsync(word, request.Name, request.Icon, cancellationToken));
        return CreatedAtAction(
            nameof(ThemesController.Get), "Themes", new { slug }, await queries.FindAsync(slug, cancellationToken));
    }
}

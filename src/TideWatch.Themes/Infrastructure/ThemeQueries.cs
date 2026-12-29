using Microsoft.EntityFrameworkCore;
using TideWatch.Themes.Application;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Infrastructure;

/// <summary>Everything the API reads.</summary>
public sealed class ThemeQueries(ThemesDbContext db)
{
    public async Task<IReadOnlyList<ThemeResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var counts = await db.Tokens
            .GroupBy(t => t.ThemeSlug)
            .Select(g => new { Slug = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Slug, g => g.Count, cancellationToken);
        var themes = await db.Themes.AsNoTracking().OrderBy(t => t.Name).ToListAsync(cancellationToken);
        return [.. themes.Select(t => ThemeResponse.From(t, counts.GetValueOrDefault(t.Slug)))];
    }

    public async Task<ThemeResponse?> FindAsync(string slug, CancellationToken cancellationToken)
    {
        var theme = await db.Themes.AsNoTracking().FirstOrDefaultAsync(t => t.Slug == slug, cancellationToken);
        return theme is null
            ? null
            : ThemeResponse.From(theme, await db.Tokens.CountAsync(t => t.ThemeSlug == slug, cancellationToken));
    }

    public async Task<Page<AssignmentResponse>?> ListTokensAsync(
        string slug, int skip, int take, CancellationToken cancellationToken)
    {
        if (!await db.Themes.AnyAsync(t => t.Slug == slug, cancellationToken))
        {
            return null;
        }

        var inTheme = db.Tokens.AsNoTracking().Where(t => t.ThemeSlug == slug);
        var tokens = await inTheme
            .OrderByDescending(t => t.AssignedAt).ThenBy(t => t.TokenAddress)
            .Skip(skip).Take(take)
            .ToListAsync(cancellationToken);
        return new Page<AssignmentResponse>(
            [.. tokens.Select(AssignmentResponse.From)], await inTheme.CountAsync(cancellationToken));
    }

    public async Task<AssignmentResponse?> FindAssignmentAsync(string tokenAddress, CancellationToken cancellationToken) =>
        await db.Tokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenAddress == tokenAddress, cancellationToken) is { } token
            ? AssignmentResponse.From(token)
            : null;

    public async Task<(int Assigned, int Unsorted)> CountAsync(CancellationToken cancellationToken)
    {
        var total = await db.Tokens.CountAsync(cancellationToken);
        var unsorted = await db.Tokens.CountAsync(t => t.ThemeSlug == Theme.UnsortedSlug, cancellationToken);
        return (total - unsorted, unsorted);
    }

    public Task<int> CountPromptsAsync(DateOnly day, CancellationToken cancellationToken) =>
        db.CopilotUsage.Where(u => u.Day == day).Select(u => u.Prompts).FirstOrDefaultAsync(cancellationToken);
}

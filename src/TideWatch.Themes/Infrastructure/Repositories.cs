using Microsoft.EntityFrameworkCore;
using TideWatch.Themes.Application;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Infrastructure;

public sealed class ThemeRepository(ThemesDbContext db) : IThemeRepository
{
    public Task<List<Theme>> ListAsync(CancellationToken cancellationToken) => db.Themes.ToListAsync(cancellationToken);

    public void Add(Theme theme) => db.Themes.Add(theme);

    public void Remove(Theme theme) => db.Themes.Remove(theme);
}

public sealed class TokenRepository(ThemesDbContext db) : ITokenRepository
{
    public Task<TokenAssignment?> FindAsync(string tokenAddress, CancellationToken cancellationToken) =>
        db.Tokens.FirstOrDefaultAsync(t => t.TokenAddress == tokenAddress, cancellationToken);

    public Task<List<TokenAssignment>> ListAsync(CancellationToken cancellationToken) =>
        db.Tokens.ToListAsync(cancellationToken);

    public Task<List<TokenAssignment>> ListUnsortedAsync(DateTimeOffset seenSince, CancellationToken cancellationToken) =>
        db.Tokens
            .Where(t => t.ThemeSlug == Theme.UnsortedSlug && t.Method != AssignmentMethod.Manual && t.LastSeenAt >= seenSince)
            .ToListAsync(cancellationToken);

    public void Add(TokenAssignment token) => db.Tokens.Add(token);
}

public sealed class CopilotUsageRepository(ThemesDbContext db) : ICopilotUsageRepository
{
    public async Task<CopilotUsage> GetOrAddAsync(DateOnly day, CancellationToken cancellationToken) =>
        await db.CopilotUsage.FirstOrDefaultAsync(u => u.Day == day, cancellationToken)
        ?? db.CopilotUsage.Add(new CopilotUsage(day)).Entity;
}

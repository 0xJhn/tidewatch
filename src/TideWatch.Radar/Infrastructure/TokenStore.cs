using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Application;
using TideWatch.Radar.Domain.Themes;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Infrastructure;

public sealed class TokenStore(RadarDbContext context) : ITokenStore
{
    private const int MaxAttempts = 10;

    public async Task<bool> ApplyAsync(
        IReadOnlyCollection<ITokenChange> changes, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var changed = await TryApplyAsync(changes, cancellationToken);

                // The in-memory database has no transactions, so a failed attempt may have saved some of it.
                return changed || attempt > 1;
            }
            catch (Exception e) when (IsConflict(e) && attempt < MaxAttempts)
            {
                // Another message got there first. Start again from what it stored. EF logs these as errors, so
                // appsettings silences its update log: failures that matter are logged by whoever called.
                context.ChangeTracker.Clear();
            }
        }
    }

    public async Task<IReadOnlyList<TrackedToken>> GetFreshAsync(
        DateTimeOffset at, CancellationToken cancellationToken)
    {
        var oldest = at - TrackedToken.MaxMarketAge;
        return await context.Tokens.AsNoTracking().Where(t => t.MarketAt >= oldest).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Theme>> GetThemesAsync(CancellationToken cancellationToken)
    {
        var assignments = await context.Tokens
            .Where(t => t.ThemeSlug != null && t.ThemeSlug != Theme.Unsorted)
            .Select(t => new { t.ThemeSlug, t.ThemeName, t.ThemeIcon, t.ThemeAt })
            .Distinct()
            .ToListAsync(cancellationToken);

        // After a rename the newest assignment has the current name.
        return [.. assignments
            .GroupBy(a => a.ThemeSlug!)
            .Select(g => g.MaxBy(a => a.ThemeAt)!)
            .Select(a => new Theme(a.ThemeSlug!, a.ThemeName!, a.ThemeIcon))];
    }

    private async Task<bool> TryApplyAsync(
        IReadOnlyCollection<ITokenChange> changes, CancellationToken cancellationToken)
    {
        var addresses = changes.Select(c => c.Address).Distinct().ToList();
        var tokens = await context.Tokens
            .Where(t => addresses.Contains(t.Address))
            .ToDictionaryAsync(t => t.Address, cancellationToken);

        foreach (var change in changes)
        {
            if (!tokens.TryGetValue(change.Address, out var token))
            {
                tokens[change.Address] = token = new TrackedToken(change.Address);
                context.Tokens.Add(token);
            }

            change.ApplyTo(token);
        }

        return await context.SaveChangesAsync(cancellationToken) > 0;
    }

    // The in-memory provider reports an existing key as an ArgumentException.
    private static bool IsConflict(Exception e) => e is DbUpdateException or ArgumentException;
}

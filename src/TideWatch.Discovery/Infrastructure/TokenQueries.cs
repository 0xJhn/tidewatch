using Microsoft.EntityFrameworkCore;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Infrastructure;

internal sealed class TokenQueries(DiscoveryDbContext context) : ITokenQueries
{
    public async Task<Page<TokenView>> SearchAsync(
        string? search, TokenSort sort, bool descending, int skip, int take, CancellationToken cancellationToken)
    {
        // Sorted here instead of in the database: there are 1,000 tokens at most, and the values sit in two tables.
        var matches = await WithLatestAsync(await Matching(search).ToListAsync(cancellationToken), cancellationToken);
        return new Page<TokenView>([.. TokenOrder.Sort(matches, sort, descending).Skip(skip).Take(take)], matches.Count);
    }

    public async Task<TokenView?> FindAsync(string address, CancellationToken cancellationToken)
    {
        var tokens = await context.Tokens.AsNoTracking()
            .Where(t => t.Address == address)
            .ToListAsync(cancellationToken);
        return (await WithLatestAsync(tokens, cancellationToken)).SingleOrDefault();
    }

    public async Task<IReadOnlyList<SnapshotView>?> GetSnapshotsAsync(
        string address, DateTimeOffset since, CancellationToken cancellationToken)
    {
        if (!await context.Tokens.AnyAsync(t => t.Address == address, cancellationToken))
        {
            return null;
        }

        var snapshots = await context.Snapshots.AsNoTracking()
            .Where(s => s.TokenAddress == address && s.TakenAt >= since)
            .OrderBy(s => s.TakenAt)
            .ToListAsync(cancellationToken);
        return [.. snapshots.Select(SnapshotView.From)];
    }

    public Task<int> CountAsync(CancellationToken cancellationToken) => context.Tokens.CountAsync(cancellationToken);

    private IQueryable<Token> Matching(string? search)
    {
        var tokens = context.Tokens.AsNoTracking();
        if (string.IsNullOrWhiteSpace(search))
        {
            return tokens;
        }

        var text = search.Trim();
        var lower = text.ToLowerInvariant();
        return tokens.Where(t =>
            t.Name.ToLower().Contains(lower) || t.Symbol.ToLower().Contains(lower) || t.Address == text);
    }

    private async Task<IReadOnlyList<TokenView>> WithLatestAsync(
        List<Token> tokens, CancellationToken cancellationToken)
    {
        var addresses = tokens.Select(t => t.Address).ToArray();
        var moments = tokens.Select(t => t.LastSeenAt).Distinct().ToArray();
        var snapshots = await context.Snapshots.AsNoTracking()
            .Where(s => moments.Contains(s.TakenAt) && addresses.Contains(s.TokenAddress))
            .ToDictionaryAsync(s => (s.TokenAddress, s.TakenAt), cancellationToken);
        return [.. tokens.Select(t => TokenView.From(t, snapshots.GetValueOrDefault((t.Address, t.LastSeenAt))))];
    }
}

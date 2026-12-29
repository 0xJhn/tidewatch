using Microsoft.EntityFrameworkCore;
using TideWatch.Trust.Application;
using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Infrastructure;

public sealed class TrustQueries(TrustDbContext context, DeepCheckStatus deepChecks) : ITrustQueries
{
    public async Task<Page<TrustScore>> ListAsync(
        Suspicion? suspicion, int skip, int take, CancellationToken cancellationToken)
    {
        var tokens = context.Tokens.AsNoTracking().Where(t => suspicion == null || t.Suspicion == suspicion);
        var page = await tokens
            // Always true, but the in-memory provider can only sort by Market if it was used before the ordering.
            .Where(t => t.Market != null)
            .OrderByDescending(t => t.TotalWeight)
            .ThenByDescending(t => t.Market!.VolumeH1)
            .ThenBy(t => t.TokenAddress)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
        return new Page<TrustScore>([.. page.Select(TrustScore.From)], await tokens.CountAsync(cancellationToken));
    }

    public async Task<TrustScore?> FindAsync(string address, CancellationToken cancellationToken)
    {
        var token = await context.Tokens.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TokenAddress == address, cancellationToken);
        return token is null ? null : TrustScore.From(token);
    }

    public async Task<TrustStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        var counts = await context.Tokens
            .GroupBy(t => t.Suspicion)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, cancellationToken);
        return new TrustStatus(
            counts.Values.Sum(),
            counts.GetValueOrDefault(Suspicion.Low),
            counts.GetValueOrDefault(Suspicion.Medium),
            counts.GetValueOrDefault(Suspicion.High),
            deepChecks.LastDeepCheckAt,
            deepChecks.LastError);
    }
}

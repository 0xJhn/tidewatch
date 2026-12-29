using Microsoft.EntityFrameworkCore;
using TideWatch.Trust.Application.DeepChecks;

namespace TideWatch.Trust.Infrastructure;

public sealed class DeepCheckCandidates(TrustDbContext context) : IDeepCheckCandidates
{
    public async Task<IReadOnlyList<DeepCheckCandidate>> SeenSinceAsync(
        DateTimeOffset since, CancellationToken cancellationToken) =>
        await context.Tokens
            .Where(t => t.Market!.TakenAt >= since)
            .Select(t => new DeepCheckCandidate(
                t.TokenAddress,
                t.Market!.PoolAddress,
                t.Market.VolumeH1,
                t.TotalWeight,
                t.Insiders == null ? null : t.Insiders.CheckedAt))
            .ToListAsync(cancellationToken);
}

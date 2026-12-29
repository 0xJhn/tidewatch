using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Application;

public interface ITrustQueries
{
    Task<Page<TrustScore>> ListAsync(Suspicion? suspicion, int skip, int take, CancellationToken cancellationToken);

    Task<TrustScore?> FindAsync(string address, CancellationToken cancellationToken);

    Task<TrustStatus> GetStatusAsync(CancellationToken cancellationToken);
}

public sealed record Page<T>(IReadOnlyList<T> Items, int Total);

public sealed record TrustStatus(
    int Scored, int Low, int Medium, int High, DateTimeOffset? LastDeepCheckAt, string? LastError);

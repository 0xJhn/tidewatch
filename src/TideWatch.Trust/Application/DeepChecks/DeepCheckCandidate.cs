namespace TideWatch.Trust.Application.DeepChecks;

public sealed record DeepCheckCandidate(
    string TokenAddress, string? PoolAddress, decimal VolumeH1, int TotalWeight, DateTimeOffset? InsidersCheckedAt);

public interface IDeepCheckCandidates
{
    Task<IReadOnlyList<DeepCheckCandidate>> SeenSinceAsync(DateTimeOffset since, CancellationToken cancellationToken);
}

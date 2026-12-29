using TideWatch.Trust.Application;
using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Infrastructure;

/// <summary>
/// Gives every write its own scope, because sources finish at the same time and a DbContext serves one caller.
/// A snapshot may save the same token at the same moment, so a failed write is tried again with fresh data.
/// </summary>
public sealed class ScopedEvidenceSink(IServiceScopeFactory scopes) : IEvidenceSink
{
    private const int Attempts = 5;

    public async Task RecordAsync(
        IReadOnlyDictionary<string, IDeepEvidence> findings, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<TrustScoring>()
                    .RecordEvidenceAsync(findings, cancellationToken);
                return;
            }
            catch (Exception) when (attempt < Attempts && !cancellationToken.IsCancellationRequested)
            {
                // A random pause keeps two sources from colliding again on the next try.
                await Task.Delay(Random.Shared.Next(20, 200) * attempt, cancellationToken);
            }
        }
    }
}

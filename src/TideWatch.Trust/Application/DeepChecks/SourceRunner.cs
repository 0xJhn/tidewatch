namespace TideWatch.Trust.Application.DeepChecks;

/// <summary>Works through one source's calls, passes on what it finds and gives up when the source seems down.</summary>
public sealed class SourceRunner(
    IEvidenceSink sink, DeepCheckStatus status, TimeProvider clock, ILogger<SourceRunner> logger)
{
    /// <summary>After this many failures a source is probably down, so the rest waits for the next round.</summary>
    private const int FailuresPerRound = 3;

    public async Task RunAsync(
        IEvidenceSource source, IReadOnlyList<DeepCheckCandidate> chosen, CancellationToken cancellationToken)
    {
        var calls = source.PlanCalls(chosen);
        if (calls.Count == 0)
        {
            return;
        }

        DateTimeOffset? succeededAt = null;
        var errors = new List<string>();
        foreach (var call in calls.TakeWhile(_ => errors.Count < FailuresPerRound))
        {
            try
            {
                var findings = await source.FetchAsync(call, cancellationToken);
                await sink.RecordAsync(findings, cancellationToken);
                succeededAt = clock.GetUtcNow();
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Deep check with {Source} failed", source.Name);
                errors.Add(exception.Message);
            }
        }

        status.Report(source.Name, succeededAt, errors.LastOrDefault());
    }
}

namespace TideWatch.Trust.Application.DeepChecks;

/// <summary>One round: pick tokens, then let every source check them on its own.</summary>
public sealed class DeepCheckCycle(
    IDeepCheckCandidates candidates,
    DeepCheckSelection selection,
    IEnumerable<IEvidenceSource> sources,
    SourceRunner runner,
    DeepCheckOptions options,
    TimeProvider clock)
{
    /// <summary>Returns how many tokens were picked.</summary>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var active = await candidates.SeenSinceAsync(clock.GetUtcNow() - options.ActiveWithin, cancellationToken);
        var chosen = selection.Pick(active);
        await Task.WhenAll(sources.Select(source => runner.RunAsync(source, chosen, cancellationToken)));
        return chosen.Count;
    }
}

namespace TideWatch.Trust.Application.DeepChecks;

/// <summary>Picks the tokens worth a scarce call: the most suspicious first, then the busiest.</summary>
public sealed class DeepCheckSelection(DeepCheckOptions options)
{
    public IReadOnlyList<DeepCheckCandidate> Pick(IEnumerable<DeepCheckCandidate> candidates)
    {
        var busiestFirst = candidates.OrderByDescending(c => c.VolumeH1).ToList();
        var suspicious = busiestFirst
            .Where(c => c.TotalWeight > 0)
            .OrderByDescending(c => c.TotalWeight)
            .Take(options.SuspiciousPerCycle);
        return [.. suspicious.Union(busiestFirst).Take(options.TokensPerCycle)];
    }
}

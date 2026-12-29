namespace TideWatch.Trust.Domain;

public sealed record Verdict(Suspicion Suspicion, IReadOnlyList<Flag> Flags);

public sealed class TrustAssessor(IEnumerable<IVolumeFlag> clues, SuspicionPolicy policy)
{
    public Verdict Assess(Evidence evidence)
    {
        var flags = clues.Select(c => c.Check(evidence)).OfType<Flag>().ToList();
        return new Verdict(policy.Judge(flags), flags);
    }
}

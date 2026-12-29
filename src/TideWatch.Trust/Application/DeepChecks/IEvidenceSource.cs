using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Application.DeepChecks;

/// <summary>A detailed source with few calls to spare. Add a source by adding a class.</summary>
public interface IEvidenceSource
{
    string Name { get; }

    /// <summary>Groups the chosen tokens, best first, into the calls worth making. Leaves out what it cannot check.</summary>
    IReadOnlyList<IReadOnlyList<DeepCheckCandidate>> PlanCalls(IReadOnlyList<DeepCheckCandidate> chosen);

    /// <summary>Makes one planned call. Tokens the source knows nothing about are missing from the result.</summary>
    Task<IReadOnlyDictionary<string, IDeepEvidence>> FetchAsync(
        IReadOnlyList<DeepCheckCandidate> call, CancellationToken cancellationToken);
}

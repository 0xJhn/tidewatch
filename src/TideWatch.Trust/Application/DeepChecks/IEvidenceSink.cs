using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Application.DeepChecks;

/// <summary>Where findings go. Safe to call from several sources at once.</summary>
public interface IEvidenceSink
{
    Task RecordAsync(IReadOnlyDictionary<string, IDeepEvidence> findings, CancellationToken cancellationToken);
}

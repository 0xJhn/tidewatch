using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Application;

public interface ITrustStore
{
    Task<Dictionary<string, TokenTrust>> FindAsync(IReadOnlyCollection<string> addresses, CancellationToken cancellationToken);

    void Add(TokenTrust token);

    /// <summary>Saves every change and sends the events that describe them.</summary>
    Task SaveAndPublishAsync(IEnumerable<object> events, CancellationToken cancellationToken);
}

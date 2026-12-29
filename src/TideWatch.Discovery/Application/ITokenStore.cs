using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Application;

public interface ITokenStore
{
    Task<IReadOnlyList<Token>> GetAllAsync(CancellationToken cancellationToken);

    void Add(Token token);

    /// <summary>Stops tracking a token. Its snapshots stay until they expire.</summary>
    void Remove(Token token);

    void AddSnapshots(IEnumerable<MarketSnapshot> snapshots);

    Task RemoveSnapshotsBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);

    /// <summary>Saves all changes together with the events that describe them. Call once per unit of work.</summary>
    Task SaveAsync(IEnumerable<object> events, CancellationToken cancellationToken);
}

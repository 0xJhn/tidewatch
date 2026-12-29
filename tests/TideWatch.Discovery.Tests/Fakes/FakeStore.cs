using TideWatch.Discovery.Application;
using TideWatch.Discovery.Contracts;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Tests.Fakes;

public sealed class FakeStore : ITokenStore
{
    public List<Token> Tokens { get; } = [];
    public List<MarketSnapshot> Snapshots { get; } = [];
    public List<object> Events { get; } = [];

    public IEnumerable<string> Observed => Events.OfType<TokenObserved>().Select(e => e.TokenAddress);
    public IEnumerable<MarketSnapshotsTaken> SnapshotMessages => Events.OfType<MarketSnapshotsTaken>();

    public Task<IReadOnlyList<Token>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Token>>([.. Tokens]);

    public void Add(Token token) => Tokens.Add(token);

    public void Remove(Token token) => Tokens.Remove(token);

    public void AddSnapshots(IEnumerable<MarketSnapshot> snapshots) => Snapshots.AddRange(snapshots);

    public Task RemoveSnapshotsBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        Snapshots.RemoveAll(s => s.TakenAt < cutoff);
        return Task.CompletedTask;
    }

    public Task SaveAsync(IEnumerable<object> events, CancellationToken cancellationToken)
    {
        Events.AddRange(events);
        return Task.CompletedTask;
    }
}

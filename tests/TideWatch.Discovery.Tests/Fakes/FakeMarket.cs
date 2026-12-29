using TideWatch.Discovery.Application;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Tests.Fakes;

/// <summary>Knows every token, unless told that it is unlisted or that its call fails.</summary>
public sealed class FakeMarket(TimeProvider clock) : IMarketData
{
    public List<int> BatchSizes { get; } = [];
    public Dictionary<string, decimal> Volumes { get; } = [];
    public HashSet<string> Unlisted { get; } = [];
    public Func<IReadOnlyCollection<string>, bool> Fails { get; set; } = _ => false;

    public Task<IReadOnlyList<TokenListing>> GetListingsAsync(
        IReadOnlyCollection<string> addresses, CancellationToken cancellationToken)
    {
        BatchSizes.Add(addresses.Count);
        return Fails(addresses)
            ? throw new HttpRequestException("market is down")
            : Task.FromResult<IReadOnlyList<TokenListing>>(
                [.. addresses.Except(Unlisted)
                    .Select(a => Sample.Listing(a, clock.GetUtcNow(), Volumes.GetValueOrDefault(a, 100)))]);
    }
}

using TideWatch.Discovery.Contracts;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Application;

public static class CoinsSpottedHandler
{
    public static Task Handle(CoinsSpotted message, DiscoverTokens discover, CancellationToken cancellationToken) =>
        discover.RunAsync(new SpottedCoins(message), cancellationToken);

    /// <summary>Coins that arrive as an event are a source like any other.</summary>
    private sealed class SpottedCoins(CoinsSpotted message) : ITokenSource
    {
        public string Name => "smart-money";

        public Task<IReadOnlyList<TokenCandidate>> FindAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TokenCandidate>>(
                [.. message.Coins.Select(c => new TokenCandidate(c.TokenAddress, ImageUrl: c.ImageUrl))]);
    }
}

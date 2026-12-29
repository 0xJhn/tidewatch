using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Application;

public interface IMarketData
{
    /// <summary>The most tokens one call can ask for.</summary>
    const int MaxBatchSize = 30;

    /// <summary>Reads each token's main listing, all taken at the same moment. Unknown tokens are left out.</summary>
    Task<IReadOnlyList<TokenListing>> GetListingsAsync(
        IReadOnlyCollection<string> addresses, CancellationToken cancellationToken);
}

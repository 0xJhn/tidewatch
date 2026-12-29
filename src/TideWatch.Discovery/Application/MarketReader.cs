using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Application;

/// <summary>Reads any number of tokens in batches. A failing batch does not cost us the others.</summary>
public sealed class MarketReader(IMarketData market, ILogger<MarketReader> logger)
{
    public async Task<MarketReading> ReadAsync(IEnumerable<string> addresses, CancellationToken cancellationToken)
    {
        var batches = new List<MarketBatch>();
        string? error = null;

        foreach (var batch in addresses.Chunk(IMarketData.MaxBatchSize))
        {
            try
            {
                batches.Add(new MarketBatch(batch, await market.GetListingsAsync(batch, cancellationToken)));
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Could not read the market of {Count} tokens", batch.Length);
                error = exception.Message;
            }
        }

        return new MarketReading(batches, error);
    }
}

/// <param name="Batches">The batches that were read.</param>
/// <param name="Error">Why the last failed batch failed, or null when all were read.</param>
public sealed record MarketReading(IReadOnlyList<MarketBatch> Batches, string? Error);

public sealed record MarketBatch(IReadOnlyList<string> Requested, IReadOnlyList<TokenListing> Listings);

using TideWatch.ServiceDefaults.Solana;
using System.Text.Json.Serialization;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Infrastructure.GeckoTerminal;

/// <summary>
/// Tokens in the pools that attract the most attention this hour, whatever their theme or age.
/// The list sorted by plain volume is no use here: mostly near-empty pools with faked trades.
/// </summary>
internal sealed class BusiestTokensSource(HttpClient http, ILogger<BusiestTokensSource> logger) : ITokenSource
{
    /// <summary>
    /// The free limit is about 5 a minute for this whole computer, and Trust's wallet checks need it more.
    /// At 4 a minute this source made them fail.
    /// </summary>
    public const int CallsPerMinute = 2;

    /// <summary>The free API stops after page 10.</summary>
    private const int LastPage = 10;
    private const int PoolsPerPage = 20;
    private const double MinLiquidityUsd = 10_000;
    private const string SolanaPrefix = "solana_";

    public string Name => "busiest-tokens";

    public async Task<IReadOnlyList<TokenCandidate>> FindAsync(CancellationToken cancellationToken)
    {
        var pools = new List<PoolDto>();
        for (var page = 1; page <= LastPage; page++)
        {
            try
            {
                var found = await ReadPageAsync(page, cancellationToken);
                pools.AddRange(found);
                if (found.Count < PoolsPerPage)
                {
                    break;
                }
            }
            catch (Exception exception) when (pools.Count > 0 && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "Stopped at page {Page} of the busiest pools", page);
                break;
            }
        }

        return [.. pools
            .Where(p => p.Attributes?.LiquidityUsd >= MinLiquidityUsd)
            .Select(p => p.Relationships?.BaseToken?.Data?.Id)
            .Where(id => id?.StartsWith(SolanaPrefix, StringComparison.Ordinal) == true)
            .Select(id => id![SolanaPrefix.Length..])
            .Where(Untrusted.IsSolanaAddress)
            .Distinct()
            .Select(address => new TokenCandidate(address))];
    }

    private async Task<IReadOnlyList<PoolDto>> ReadPageAsync(int page, CancellationToken cancellationToken) =>
        (await http.GetFromJsonAsync<PoolsDto>(
            $"networks/solana/trending_pools?duration=1h&page={page}", cancellationToken))?.Data ?? [];

    private sealed record PoolsDto(IReadOnlyList<PoolDto>? Data);
    private sealed record PoolDto(AttributesDto? Attributes, RelationshipsDto? Relationships);
    private sealed record AttributesDto([property: JsonPropertyName("reserve_in_usd")] double? LiquidityUsd);
    private sealed record RelationshipsDto([property: JsonPropertyName("base_token")] ReferenceDto? BaseToken);
    private sealed record ReferenceDto(IdentityDto? Data);
    private sealed record IdentityDto(string? Id);
}

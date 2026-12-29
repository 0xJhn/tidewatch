using System.Text.Json.Serialization;
using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Infrastructure.Sources;

/// <summary>Counts the unique traders behind a pool's trades, 30 pools per call.</summary>
public sealed class GeckoTerminalSource(HttpClient http, TimeProvider clock) : IEvidenceSource
{
    /// <summary>The documented limit is unclear (10 or 30), so stay below both.</summary>
    public const int CallsPerMinute = 8;

    /// <summary>The API answers 400 "maximum 30 addresses allowed" above this.</summary>
    private const int PoolsPerCall = 30;

    public string Name => "GeckoTerminal";

    public IReadOnlyList<IReadOnlyList<DeepCheckCandidate>> PlanCalls(IReadOnlyList<DeepCheckCandidate> chosen) =>
        [.. chosen.Where(c => !string.IsNullOrWhiteSpace(c.PoolAddress)).Chunk(PoolsPerCall)];

    public async Task<IReadOnlyDictionary<string, IDeepEvidence>> FetchAsync(
        IReadOnlyList<DeepCheckCandidate> call, CancellationToken cancellationToken)
    {
        var pools = string.Join(',', call.Select(c => Uri.EscapeDataString(c.PoolAddress!)));
        var response = await http.GetFromJsonAsync<PoolsResponse>(
            $"networks/solana/pools/multi/{pools}", cancellationToken);

        var now = clock.GetUtcNow();
        var statsByPool = new Dictionary<string, IDeepEvidence>();
        foreach (var pool in response?.Data ?? [])
        {
            if (pool.Attributes is
                {
                    Address: { } address,
                    Transactions.H1: { Buys: { } buys, Sells: { } sells, UniqueTraders: { } traders },
                })
            {
                statsByPool[address] = new TraderStats(buys + sells, traders, now);
            }
        }

        return call
            .Where(c => statsByPool.ContainsKey(c.PoolAddress!))
            .ToDictionary(c => c.TokenAddress, c => statsByPool[c.PoolAddress!]);
    }

    private sealed record PoolsResponse(IReadOnlyList<Pool>? Data);
    private sealed record Pool(PoolAttributes? Attributes);
    private sealed record PoolAttributes(string? Address, Transactions? Transactions);
    private sealed record Transactions(HourOfTrades? H1);
    private sealed record HourOfTrades(
        int? Buys, int? Sells, [property: JsonPropertyName("unique_traders")] int? UniqueTraders);
}

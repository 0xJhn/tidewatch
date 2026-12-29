using System.Net.Http.Json;
using System.Text.Json;

namespace TideWatch.Discovery.Infrastructure.DexScreener;

/// <summary>DEX Screener's lists of new profiles and trending themes, which share the stricter rate limit.</summary>
internal sealed class DexScreenerListsClient(HttpClient http)
{
    public async Task<IReadOnlyList<ProfileDto>> GetLatestProfilesAsync(CancellationToken cancellationToken) =>
        DexScreenerJson.ReadItems<ProfileDto>(
            await http.GetFromJsonAsync<JsonElement>("token-profiles/latest/v1", cancellationToken));

    public async Task<IReadOnlyList<MetaDto>> GetTrendingMetasAsync(CancellationToken cancellationToken) =>
        DexScreenerJson.ReadItems<MetaDto>(
            await http.GetFromJsonAsync<JsonElement>("metas/trending/v1", cancellationToken));

    public async Task<IReadOnlyList<PairDto>> GetMetaPairsAsync(string slug, CancellationToken cancellationToken)
    {
        var meta = await http.GetFromJsonAsync<MetaDetailDto>(
            $"metas/meta/v1/{Uri.EscapeDataString(slug)}", cancellationToken);
        return DexScreenerJson.ReadItems<PairDto>(meta?.Pairs ?? default);
    }
}

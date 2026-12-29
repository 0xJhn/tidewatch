using TideWatch.ServiceDefaults.Solana;
using System.Net.Http.Json;
using System.Text.Json;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Infrastructure.DexScreener;

internal sealed class DexScreenerMarketData(HttpClient http, TimeProvider clock) : IMarketData
{
    private static readonly long LastUnixMillisecond = DateTimeOffset.MaxValue.ToUnixTimeMilliseconds();

    public async Task<IReadOnlyList<TokenListing>> GetListingsAsync(
        IReadOnlyCollection<string> addresses, CancellationToken cancellationToken)
    {
        var response = await http.GetFromJsonAsync<JsonElement>(
            $"tokens/v1/solana/{string.Join(',', addresses)}", cancellationToken);
        var takenAt = clock.GetUtcNow();
        var requested = addresses.ToHashSet();

        return [.. DexScreenerJson.ReadItems<PairDto>(response)
            .Select(pair => ToListing(pair, takenAt))
            .OfType<TokenListing>()
            .Where(listing => requested.Contains(listing.Snapshot.TokenAddress))
            .GroupBy(listing => listing.Snapshot.TokenAddress)
            .Select(TokenListing.PickMain)
            .OfType<TokenListing>()];
    }

    /// <summary>Null when the pair lacks what every token needs: an address, a name and a price.</summary>
    private static TokenListing? ToListing(PairDto pair, DateTimeOffset takenAt)
    {
        var name = Untrusted.Text(pair.BaseToken?.Name);
        var symbol = Untrusted.Text(pair.BaseToken?.Symbol);
        if (pair is not { BaseToken.Address: { } address, PriceUsd: { } price } || (name ?? symbol) is not { } anyName)
        {
            return null;
        }

        return new TokenListing(
            name ?? anyName,
            symbol ?? anyName,
            Untrusted.Link(pair.Url) ?? $"https://dexscreener.com/solana/{address}",
            Untrusted.Link(pair.Info?.ImageUrl),
            new MarketSnapshot
            {
                TokenAddress = address,
                TakenAt = takenAt,
                PoolAddress = pair.PairAddress,
                PriceUsd = price,
                LiquidityUsd = pair.Liquidity?.Usd,
                MarketCapUsd = pair.MarketCap,
                VolumeH1 = pair.Volume?.H1 ?? 0,
                VolumeH24 = pair.Volume?.H24 ?? 0,
                BuysH1 = pair.Txns?.H1?.Buys ?? 0,
                SellsH1 = pair.Txns?.H1?.Sells ?? 0,
                PriceChangeH1 = pair.PriceChange?.H1,
                PriceChangeH24 = pair.PriceChange?.H24,
                PairCreatedAt = ToTime(pair.PairCreatedAt),
            });
    }

    private static DateTimeOffset? ToTime(decimal? unixMilliseconds) =>
        unixMilliseconds is > 0 and var value && value <= LastUnixMillisecond
            ? DateTimeOffset.FromUnixTimeMilliseconds((long)value)
            : null;
}

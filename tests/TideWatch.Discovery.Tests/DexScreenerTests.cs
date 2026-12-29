using Microsoft.Extensions.Logging.Abstractions;
using TideWatch.Discovery.Domain;
using TideWatch.Discovery.Infrastructure.DexScreener;
using TideWatch.Discovery.Tests.Fakes;

namespace TideWatch.Discovery.Tests;

public class DexScreenerTests
{
    private const string Goat = "CzLSujWBLFsSjncfkh59rUFqvafWcY5tzedWJSuypump";
    private const string Sol = "So11111111111111111111111111111111111111112";

    private readonly FakeDexScreener _api = new();
    private readonly FakeClock _clock = new();

    [Fact]
    public async Task A_complete_pair_is_read_in_full()
    {
        var listing = Assert.Single(await Listings($$"""
            [{ "chainId": "solana", "pairAddress": "pool", "url": "https://dexscreener.com/solana/pool",
               "baseToken": { "address": "{{Goat}}", "name": "Goatseus Maximus ", "symbol": "GOAT" },
               "priceUsd": "0.009862", "txns": { "h1": { "buys": 12, "sells": 13 } },
               "volume": { "h1": 2185.09, "h24": 30040.44 }, "priceChange": { "h1": 0.8, "h24": -1.46 },
               "liquidity": { "usd": 929742.73 }, "marketCap": 9862213, "pairCreatedAt": 1728595144000,
               "info": { "imageUrl": "https://cdn.dexscreener.com/goat.png" } }]
            """));

        Assert.Equal(
            ("Goatseus Maximus", "GOAT", "https://dexscreener.com/solana/pool", "https://cdn.dexscreener.com/goat.png"),
            (listing.Name, listing.Symbol, listing.Url, listing.ImageUrl));
        Assert.Equivalent(new MarketSnapshot
        {
            TokenAddress = Goat, TakenAt = _clock.Now, PoolAddress = "pool", PriceUsd = 0.009862m,
            LiquidityUsd = 929742.73m, MarketCapUsd = 9862213, VolumeH1 = 2185.09m, VolumeH24 = 30040.44m,
            BuysH1 = 12, SellsH1 = 13, PriceChangeH1 = 0.8m, PriceChangeH24 = -1.46m,
            PairCreatedAt = new DateTimeOffset(2024, 10, 10, 21, 19, 4, TimeSpan.Zero),
        }, listing.Snapshot, strict: true);
    }

    [Theory]
    [InlineData("")]
    [InlineData("""
        , "txns": null, "volume": null, "priceChange": null, "liquidity": null, "info": null, "url": null,
        "marketCap": null, "pairCreatedAt": null
        """)]
    [InlineData("""
        , "txns": { "h1": null }, "volume": { "h1": null }, "priceChange": {}, "liquidity": { "usd": null },
        "info": {}, "url": "javascript:alert(1)", "marketCap": 1e40, "pairCreatedAt": 99999999999999999
        """)]
    public async Task Missing_or_unusable_fields_get_a_neutral_value(string fields)
    {
        var listing = Assert.Single(await Listings(
            $$"""[{ "baseToken": { "address": "{{Goat}}", "symbol": "GOAT" }, "priceUsd": "1" {{fields}} }]"""));

        Assert.Equal(("GOAT", $"https://dexscreener.com/solana/{Goat}", null),
            (listing.Name, listing.Url, listing.ImageUrl));
        Assert.Equivalent(
            new MarketSnapshot { TokenAddress = Goat, TakenAt = _clock.Now, PriceUsd = 1 },
            listing.Snapshot, strict: true);
    }

    [Fact]
    public async Task Unusable_pairs_do_not_cost_us_the_good_one()
    {
        var listing = Assert.Single(await Listings($$"""
            [null, 5, {}, { "baseToken": null, "priceUsd": "1" },
             { "baseToken": { "address": "{{Goat}}", "name": "No price" } },
             { "baseToken": { "address": "{{Goat}}" }, "priceUsd": "1" },
             { "baseToken": { "address": "{{Goat}}", "name": "Half an emoji \ud83d" }, "priceUsd": "1" },
             { "baseToken": { "address": "{{Goat}}", "name": "Wrong type" }, "priceUsd": "1", "txns": [] },
             { "baseToken": { "address": "{{Goat}}", "name": "Good\u0000" }, "priceUsd": "1" }]
            """));

        Assert.Equal("Good", listing.Name);
    }

    [Fact]
    public async Task A_pool_where_the_token_is_only_the_quote_side_is_ignored() =>
        Assert.Empty(await Listings($$"""
            [{ "baseToken": { "address": "{{Sol}}", "name": "SOL" }, "quoteToken": { "address": "{{Goat}}" }, "priceUsd": "1" }]
            """));

    [Fact]
    public async Task All_addresses_go_into_one_call()
    {
        _api.Responses["/tokens/v1/solana/"] = "[]";

        await Market().GetListingsAsync([Goat, Sol], default);

        Assert.Equal([$"/tokens/v1/solana/{Goat},{Sol}"], _api.Requests);
    }

    [Fact]
    public async Task Profiles_from_other_chains_and_odd_addresses_are_skipped()
    {
        _api.Responses["/token-profiles/latest/v1"] = $$"""
            [{ "chainId": "base", "tokenAddress": "{{Sol}}" },
             { "chainId": "solana", "tokenAddress": "not,an/address" },
             { "chainId": "solana" },
             { "chainId": "solana", "tokenAddress": "{{Goat}}", "description": "", "icon": "https://cdn.test/g.png" },
             { "chainId": "solana", "tokenAddress": "{{Goat}}", "description": "Twice" }]
            """;

        var found = await new LatestProfilesSource(new DexScreenerListsClient(_api.Client())).FindAsync(default);

        Assert.Equal([new TokenCandidate(Goat, null, "https://cdn.test/g.png")], found);
    }

    [Fact]
    public async Task A_meta_names_the_theme_and_a_broken_meta_is_skipped()
    {
        _api.Responses["/metas/trending/v1"] = """[{ "slug": "broken" }, { "slug": "ai" }, { "name": "?" }, { "slug": "cat" }]""";
        _api.Responses["/metas/meta/v1/ai"] = Meta(Goat);
        _api.Responses["/metas/meta/v1/cat"] = Meta(Goat, Sol);

        Assert.Equal([new(Goat, ThemeHint: "ai"), new(Sol, ThemeHint: "cat")], await Metas().FindAsync(default));
    }

    [Fact]
    public async Task When_no_meta_can_be_read_the_source_fails()
    {
        _api.Responses["/metas/trending/v1"] = """[{ "slug": "ai" }]""";

        await Assert.ThrowsAsync<HttpRequestException>(() => Metas().FindAsync(default));
    }

    private static string Meta(params string[] addresses) =>
        $$"""
        { "pairs": [{ "chainId": "base", "baseToken": { "address": "{{Sol}}" } },
          {{string.Join(',', addresses.Select(a => $$"""{ "chainId": "solana", "baseToken": { "address": "{{a}}" } }"""))}}] }
        """;

    private TrendingMetasSource Metas() =>
        new(new DexScreenerListsClient(_api.Client()), NullLogger<TrendingMetasSource>.Instance);

    private DexScreenerMarketData Market() => new(_api.Client(), _clock);

    private Task<IReadOnlyList<TokenListing>> Listings(string json)
    {
        _api.Responses["/tokens/v1/solana/"] = json;
        return Market().GetListingsAsync([Goat], default);
    }
}

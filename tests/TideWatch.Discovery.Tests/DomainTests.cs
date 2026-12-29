using TideWatch.Discovery.Domain;
using TideWatch.Discovery.Tests.Fakes;

namespace TideWatch.Discovery.Tests;

public class DomainTests
{
    private static readonly DateTimeOffset Now = new FakeClock().Now;

    [Fact]
    public void The_most_liquid_pool_is_the_main_one() =>
        Assert.Equal(900, Pick((volume: 5, liquidity: 900), (volume: 5000, liquidity: 10))?.LiquidityUsd);

    [Fact]
    public void A_pool_with_known_liquidity_beats_a_busier_one_without() =>
        Assert.Equal(10, Pick((volume: 5000, liquidity: null), (volume: 5, liquidity: 10))?.LiquidityUsd);

    [Fact]
    public void Without_liquidity_the_busiest_pool_is_the_main_one() =>
        Assert.Equal(70, Pick((volume: 5, liquidity: null), (volume: 70, liquidity: null), (volume: 6, liquidity: 0))?.VolumeH24);

    [Fact]
    public void No_pools_means_no_main_pool() => Assert.Null(Pick());

    [Fact]
    public void Nothing_is_dropped_below_the_limit() =>
        Assert.Empty(TrackingLimit.SelectOverflow([Old(1, 0), Old(2, 0)], 2, Now));

    [Fact]
    public void The_quietest_tokens_are_dropped_first() =>
        Assert.Equal([Sample.Address(2), Sample.Address(3)], Dropped(2, Old(1, 50), Old(2, 1), Old(3, 2), Old(4, 60)));

    [Fact]
    public void A_quiet_token_in_its_first_hour_outlives_a_busy_old_one() =>
        Assert.Equal([Sample.Address(2)], Dropped(1, New(1, 0), Old(2, 9999)));

    [Fact]
    public void Tokens_in_their_first_hour_are_dropped_when_there_is_nothing_else() =>
        Assert.Equal([Sample.Address(3), Sample.Address(2)], Dropped(1, New(1, 5), New(2, 1), Old(3, 9999)));

    [Fact]
    public void The_first_theme_hint_stays()
    {
        var token = Old(1, 0);

        Assert.True(token.Enrich(new TokenCandidate(token.Address, ThemeHint: "ai")));
        Assert.False(token.Enrich(new TokenCandidate(token.Address, ThemeHint: "cat")));
        Assert.Equal("ai", token.ThemeHint);
    }

    [Fact]
    public void A_source_that_knows_less_does_not_erase_the_description()
    {
        var token = Old(1, 0);
        token.Enrich(new TokenCandidate(token.Address, Description: "A dog."));

        Assert.False(token.Enrich(new TokenCandidate(token.Address)));
        Assert.Equal("A dog.", token.Description);
    }

    private static MarketSnapshot? Pick(params (decimal volume, decimal? liquidity)[] pools) =>
        TokenListing.PickMain(pools.Select(p => Sample.Listing("a", Now, p.volume, p.liquidity)))?.Snapshot;

    private static IEnumerable<string> Dropped(int max, params Token[] tokens) =>
        TrackingLimit.SelectOverflow(tokens, max, Now).Select(t => t.Address);

    private static Token Old(int number, decimal volume) => Sample.Token(number, Now.AddHours(-1), volume);

    private static Token New(int number, decimal volume) => Sample.Token(number, Now.AddMinutes(-59), volume);
}

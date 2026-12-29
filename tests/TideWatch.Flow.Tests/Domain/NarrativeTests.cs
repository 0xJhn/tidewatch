using TideWatch.Flow.Domain.Calls;
using TideWatch.Flow.Domain.Narratives;
using static TideWatch.Flow.Tests.Fakes.Sample;

namespace TideWatch.Flow.Tests.Domain;

public class NarrativeTests
{
    [Fact]
    public void Ranks_the_themes_by_who_is_buying()
    {
        var narratives = Narratives.Rank(
            [
                Buy("a", "cat", -5), Buy("b", "cat", -4), Buy("a", "cat", -70, usd: 50),
                Sell("a", "dog", -5), Sell("b", "dog", -4), Sell("c", "dog", -3),
                Buy("a", "stray", -5),
            ],
            [Coin("frog") with { VolumeUsd = 500 }, Coin("faked") with { VolumeUsd = 9_000, IsWashTraded = true }],
            Labels(("cat", "cats"), ("dog", "dogs"), ("frog", "frogs"), ("faked", "fakes"), ("quiet", "quiet")), Noon);

        // Nothing from "fakes": invented volume is no story. Nothing from "quiet": nobody trades it.
        Assert.Equal(["cats", "frogs", "dogs"], narratives.Select(n => n.Slug));
        Assert.Equal([NarrativeMood.MoneyIn, NarrativeMood.Quiet, NarrativeMood.MoneyOut], narratives.Select(n => n.Mood));
        Assert.Equal((200, 50), (narratives[0].NetUsd, narratives[0].NetUsdBefore));
        Assert.Equal("2 watched wallets buying, 0 selling. $200 net in, more than the hour before.", narratives[0].Summary);
        Assert.Equal("No watched wallets yet. 1 coin is trending.", narratives[1].Summary);
    }

    [Fact]
    public void An_older_label_changes_nothing()
    {
        var label = new ThemeLabel("coin");
        label.Assign("new", "New", null, Noon);
        label.Assign("old", "Old", null, Noon.AddMinutes(-1));
        Assert.Equal("new", label.Slug);
    }

    [Fact]
    public void A_wave_needs_different_people_and_growth()
    {
        Launch[] launches =
        [
            Launched("Moon Otter", "p1"), Launched("OTTER king", "p2"), Launched("otter", "p3", marketCap: 9),
            Launched("Spam one", "bot"), Launched("Spam two", "bot"), Launched("Spam three", "bot"),
            Launched("Old news", "p1", -40), Launched("Old news", "p2", -40), Launched("Old news", "p3", -40),
        ];
        var wave = Assert.Single(WordWaves.Find(launches, Noon));
        Assert.Equal(("otter", 3, 0, 3), (wave.Word, wave.Coins, wave.CoinsBefore, wave.Creators));
        Assert.Equal(9, wave.Biggest[0].MarketCapUsd);
    }

    [Fact]
    public void Everyday_words_are_no_story() =>
        Assert.Empty(WordWaves.Find([Launched("The Coin", "1"), Launched("the coin", "2"), Launched("THE COIN", "3")], Noon));

    [Fact]
    public void Helper_coins_that_say_do_not_buy_are_no_story() =>
        Assert.Empty(WordWaves.Find(
            [Launched("DO NOT BUY, routing", "1"), Launched("routing, do not buy", "2"), Launched("Do not buy routing", "3")], Noon));

    [Fact]
    public void A_callers_record_shows_who_sells_into_their_own_call()
    {
        CoinCall Call(string id, decimal peak, decimal now, bool sold) =>
            new(id, Noon, "w", "Ann", null, null, 0, false, "c", "C", null, null, 1, 1, peak, now, 0, sold);
        var record = CallerRecord.From([Call("1", 3, -50, true), Call("2", 1, -10, false)])["w"];
        Assert.Equal(new CallerRecord(2, 2, -30, 1, 1), record);
    }

    private static Launch Launched(string name, string creator, int minute = -5, decimal? marketCap = null) =>
        new(Guid.NewGuid().ToString(), name, "", creator, marketCap, Noon.AddMinutes(minute));

    private static Dictionary<string, ThemeLabel> Labels(params (string Coin, string Slug)[] themes) =>
        themes.ToDictionary(t => Address(t.Coin), t =>
        {
            var label = new ThemeLabel(Address(t.Coin));
            label.Assign(t.Slug, t.Slug, null, Noon);
            return label;
        });
}

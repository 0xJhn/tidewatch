using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Tests;

public class ClassifierTests
{
    private readonly KeywordClassifier _keywords = new();
    private readonly SourceHintClassifier _hints = new();

    [Fact]
    public void One_word_in_the_name_beats_many_in_the_description()
    {
        Theme[] themes = [Some.Theme("ai", "ai", "agent", "robot"), Some.Theme("frogs", "frog")];

        Assert.Equal("frogs", _keywords.Classify(Some.Token("Frog", description: "ai agent robot"), themes));
    }

    [Fact]
    public void More_words_beat_fewer()
    {
        Theme[] themes = [Some.Theme("a", "cat"), Some.Theme("b", "space", "rocket")];

        Assert.Equal("b", _keywords.Classify(Some.Token("Cat Space Rocket"), themes));
    }

    [Fact]
    public void The_symbol_counts_as_much_as_the_name() =>
        Assert.Equal("dog", _keywords.Classify(Some.Token("Nothing", "WIF"), BuiltInThemes.All));

    [Fact]
    public void A_tie_goes_to_the_first_slug_whatever_the_order()
    {
        Theme[] themes = [Some.Theme("cat", "cat"), Some.Theme("ai", "gpt")];

        Assert.Equal("ai", _keywords.Classify(Some.Token("GPTcat"), themes));
        Assert.Equal("ai", _keywords.Classify(Some.Token("GPTcat"), [.. themes.Reverse()]));
    }

    [Theory]
    [InlineData("Kamino", "KMNO", "defi")]
    [InlineData("Weird Perps", "WEIRD", "defi")]
    [InlineData("Jupiter", "JUP", "defi")]
    [InlineData("Stonks", "STONKS", "stonks")]
    [InlineData("Leverage Larry", "REKT", "degen")]
    public void Finance_apps_are_kept_apart_from_finance_jokes(string name, string symbol, string slug) =>
        Assert.Equal(slug, _keywords.Classify(Some.Token(name, symbol), BuiltInThemes.All));

    [Fact]
    public void No_keyword_means_no_opinion() => Assert.Null(_keywords.Classify(Some.Token(), BuiltInThemes.All));

    [Theory]
    [InlineData("ai", "ai")]
    [InlineData("cat", "cat")]
    [InlineData("meme-hall-of-fame", "classic-memes")]
    [InlineData("dog", "dog")]
    [InlineData("chinese", "chinese")]
    [InlineData("character", "character")]
    [InlineData("stonks", "stonks")]
    [InlineData("internet-animals", "animals")]
    [InlineData("degen", "degen")]
    [InlineData("elon-musk", "elon-musk")]
    [InlineData("slang", "brainrot")]
    [InlineData("tiktok", "brainrot")]
    [InlineData("x402", "x402")]
    [InlineData("knockoff-legends", "classic-memes")]
    [InlineData("brainrot", "brainrot")]
    [InlineData("celebrity", "celebrity")]
    [InlineData("nft", "nft")]
    [InlineData("trump", "politics")]
    public void Every_hint_seen_live_has_a_theme(string hint, string slug) =>
        Assert.Equal(slug, _hints.Classify(Some.Token(hint: hint), BuiltInThemes.All));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("never-heard-of-it")]
    [InlineData("unsorted")]
    public void Any_other_hint_passes(string? hint) =>
        Assert.Null(_hints.Classify(Some.Token(hint: hint), BuiltInThemes.All));

    [Fact]
    public void A_theme_named_after_a_merged_hint_takes_it_over() =>
        Assert.Equal("trump", _hints.Classify(Some.Token(hint: "trump"), [.. BuiltInThemes.All, Some.Theme("trump")]));

    [Fact]
    public void Built_in_themes_are_valid()
    {
        Assert.All(BuiltInThemes.All, t => Assert.Matches(Theme.SlugPattern, t.Slug));
        Assert.All(BuiltInThemes.All, t => Assert.True(t.IsBuiltIn));
        Assert.Contains(BuiltInThemes.All, t => t.IsUnsorted);
    }

    [Fact]
    public void Hostile_text_is_made_safe_to_store() =>
        Assert.Equal("a b\uFFFDc", SafeText.Clean("a\0b\uD800c" + new string('x', 50), 5));
}

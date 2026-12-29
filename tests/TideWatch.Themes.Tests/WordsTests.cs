using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Tests;

public class WordsTests
{
    [Theory]
    [InlineData("AI", "ai")]
    [InlineData("$AI!", "ai")]
    [InlineData("AIAgent", "ai")]
    [InlineData("AIcat", "ai")]
    [InlineData("ai16z", "ai")]
    [InlineData("GPTcat", "gpt")]
    [InlineData("GPTcat", "cat")]
    [InlineData("SpaceCat", "cat")]
    [InlineData("grumpy_cat", "cat")]
    [InlineData("ElonMusk", "elon musk")]
    [InlineData("Elon - Musk", "elon musk")]
    [InlineData("x402 pay", "x402")]
    [InlineData("牛来了 Coin", "牛来了")]
    public void Finds_whole_words(string text, string keyword) => Assert.True(Words.In(text).Contain(keyword));

    [Theory]
    [InlineData("Airdrop", "ai")]
    [InlineData("AIRDROP", "ai")]
    [InlineData("Bonsai chair paid", "ai")]
    [InlineData("Catalyst", "cat")]
    [InlineData("Dogma", "dog")]
    [InlineData("musk elon", "elon musk")]
    [InlineData("", "ai")]
    public void Ignores_words_inside_other_words(string text, string keyword) =>
        Assert.False(Words.In(text).Contain(keyword));

    [Fact]
    public void Prose_ignores_web_addresses()
    {
        var words = Words.InProse("A frog. See https://goat.ai/ai, www.goat.ai and goat.ai/buy now");

        Assert.False(words.Contain("ai"));
        Assert.True(words.Contain("frog"));
        Assert.True(words.Contain("now"));
    }

    [Fact]
    public void Keywords_are_stored_in_the_form_that_matches() =>
        Assert.Equal("ai agent", Words.Normalize("  AI-Agent! "));
}

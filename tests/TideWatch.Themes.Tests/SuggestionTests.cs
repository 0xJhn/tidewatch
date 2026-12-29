using TideWatch.Themes.Application;

namespace TideWatch.Themes.Tests;

public sealed class SuggestionTests : IDisposable
{
    private readonly TestService _service = new();

    public void Dispose() => _service.Dispose();

    [Fact]
    public async Task A_word_shared_by_four_unsorted_tokens_is_suggested()
    {
        await ObserveAll("Peanut One", "PeanutTwo", "Mr Peanut", "Peanut Coin");

        var suggestion = Assert.Single(await Suggest());
        Assert.Equal(("peanut", 4), (suggestion.Word, suggestion.TokenCount));
        Assert.Equal(3, suggestion.Examples.Count);
    }

    [Theory]
    [InlineData("Peanut One", "Peanut Two", "Peanut Three", "Other")]
    [InlineData("The Official Coin A", "The Official Coin B", "The Official Coin C", "The Official Coin D")]
    [InlineData("Zed 2026", "Yam 2026", "Xis 2026", "Wok 2026")]
    [InlineData("Peanut Cat", "Peanut Dog", "Peanut Frog", "Peanut Pizza")]
    public async Task Too_few_filler_numbers_and_sorted_tokens_do_not_count(params string[] names)
    {
        await ObserveAll(names);

        Assert.Empty(await Suggest());
    }

    [Fact]
    public async Task One_token_repeating_a_word_counts_once()
    {
        await ObserveAll("Peanut peanut peanut peanut");

        Assert.Empty(await Suggest());
    }

    [Fact]
    public async Task Parts_of_a_suggested_word_are_left_out()
    {
        await ObserveAll("NUTTYking", "NUTTYqueen", "NUTTYprince", "NUTTYduke");

        Assert.Equal(["nutty"], (await Suggest()).Select(s => s.Word));
    }

    [Fact]
    public async Task Tokens_not_seen_for_six_hours_do_not_count()
    {
        await ObserveAll("Peanut One", "Peanut Two", "Peanut Three", "Peanut Four");
        _service.Clock.Advance(TimeSpan.FromHours(6.1));

        Assert.Empty(await Suggest());
    }

    [Fact]
    public async Task Tokens_the_owner_left_unsorted_do_not_count()
    {
        await ObserveAll("Peanut One", "Peanut Two", "Peanut Three", "Peanut Four");
        await _service.Assign("0", "unsorted");

        Assert.Empty(await Suggest());
    }

    [Fact]
    public async Task Accepting_creates_the_theme_and_re_sorts()
    {
        await ObserveAll("Peanut One", "Peanut Two", "Peanut Three", "Peanut Four");

        Assert.Equal("peanut", await Accept("peanut", "Peanuts!"));

        Assert.Equal("peanut", (await _service.Token("0")).ThemeSlug);
        Assert.Equal(4, _service.Sent.Count(e => e.ThemeName == "Peanuts!"));
        Assert.Empty(await Suggest());
    }

    [Fact]
    public async Task A_word_in_another_script_gets_its_slug_from_the_name()
    {
        await ObserveAll("牛 A", "牛牛牛 B", "牛牛牛 C", "牛牛牛 D", "牛牛牛 E");

        await Assert.ThrowsAsync<ConflictException>(() => Accept("牛牛牛", "牛"));
        Assert.Equal("lucky-cows", await Accept("牛牛牛", "Lucky cows!"));
    }

    [Fact]
    public async Task Only_a_current_suggestion_can_be_accepted() =>
        await Assert.ThrowsAsync<NotFoundException>(() => Accept("peanut", "Peanuts"));

    private async Task ObserveAll(params string[] names)
    {
        for (var i = 0; i < names.Length; i++)
        {
            await _service.Observe($"{i}", names[i]);
        }
    }

    private Task<IReadOnlyList<ThemeSuggestion>> Suggest() =>
        _service.Get<ThemeSuggester, IReadOnlyList<ThemeSuggestion>>(s => s.SuggestAsync(default));

    private Task<string> Accept(string word, string name) =>
        _service.Get<SuggestionAccepter, string>(a => a.AcceptAsync(word, name, "🥜", default));
}

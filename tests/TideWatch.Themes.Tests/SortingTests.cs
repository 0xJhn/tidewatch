using Microsoft.EntityFrameworkCore;
using TideWatch.Themes.Application;
using TideWatch.Themes.Domain;
using TideWatch.Themes.Infrastructure;

namespace TideWatch.Themes.Tests;

public sealed class SortingTests : IDisposable
{
    private readonly TestService _service = new();

    public void Dispose() => _service.Dispose();

    [Fact]
    public async Task The_source_hint_goes_before_keywords()
    {
        await _service.Observe("t", "Space Cat", hint: "dog");

        var sent = Assert.Single(_service.Sent);
        Assert.Equal(("dog", "Dogs", "🐶", AssignmentMethod.SourceHint),
            (sent.ThemeSlug, sent.ThemeName, sent.ThemeIcon, sent.Method));
    }

    [Fact]
    public async Task An_unknown_hint_falls_through_to_keywords()
    {
        await _service.Observe("t", "Space Cat", hint: "brand-new-meta");

        Assert.Equal(("cat", AssignmentMethod.Keyword), (_service.Sent[0].ThemeSlug, _service.Sent[0].Method));
        Assert.DoesNotContain(await Themes(), t => t.Slug == "brand-new-meta");
    }

    [Fact]
    public async Task What_fits_nowhere_is_unsorted()
    {
        await _service.Observe("t", "Qwerty");

        Assert.Equal("unsorted", Assert.Single(_service.Sent).ThemeSlug);
    }

    [Fact]
    public async Task An_unchanged_token_is_repeated_at_most_every_five_minutes()
    {
        await _service.Observe("t", "Cat");
        _service.Clock.Advance(TimeSpan.FromMinutes(4));
        await _service.Observe("t", "Cat");
        Assert.Single(_service.Sent);

        _service.Clock.Advance(TimeSpan.FromMinutes(1));
        await _service.Observe("t", "Cat");
        await _service.Observe("t", "Cat");
        Assert.Equal(2, _service.Sent.Count);
        Assert.Equal(_service.Sent[0], _service.Sent[1]);
    }

    [Fact]
    public async Task New_metadata_re_sorts_at_once_but_old_metadata_does_not()
    {
        var start = _service.Clock.GetUtcNow();
        await _service.Observe("t", "Cat", at: start);
        await _service.Observe("t", "Dog", at: start.AddSeconds(1));
        await _service.Observe("t", "Frog", at: start.AddSeconds(-1));

        Assert.Equal(["cat", "dog"], _service.Sent.Select(e => e.ThemeSlug));
    }

    [Fact]
    public async Task A_manual_choice_survives_new_metadata_and_keyword_changes()
    {
        await _service.Observe("t", "Cat");
        await _service.Assign("t", "food");
        await _service.Observe("t", "Dog", hint: "dog");
        await _service.Do<ThemeEditor>(e => e.UpdateAsync("frogs", Details("Frogs", "dog"), default));

        var token = await _service.Token("t");
        Assert.Equal(("food", AssignmentMethod.Manual), (token.ThemeSlug, token.Method));
        Assert.Equal(["cat", "food"], _service.Sent.Select(e => e.ThemeSlug));
    }

    [Fact]
    public async Task A_manual_choice_made_while_sorting_is_not_overwritten()
    {
        await _service.Observe("t", "Cat");
        var attempts = 0;

        await _service.Do<ThemesDbContext>(async db =>
        {
            // The owner is faster than the first attempt, which has already read the token.
            var token = await db.Tokens.SingleAsync();
            if (attempts++ == 0)
            {
                await _service.Assign("t", "food");
            }

            if (!token.IsManual)
            {
                token.AssignTo("dog", AssignmentMethod.Keyword, _service.Clock.GetUtcNow());
                await db.SaveChangesAsync();
            }
        });

        Assert.Equal(2, attempts);
        Assert.Equal("food", (await _service.Token("t")).ThemeSlug);
    }

    [Fact]
    public async Task Unknown_tokens_and_themes_cannot_be_assigned()
    {
        await _service.Observe("t", "Cat");

        await Assert.ThrowsAsync<NotFoundException>(() => _service.Assign("other", "cat"));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.Assign("t", "other"));
    }

    [Fact]
    public async Task A_new_theme_takes_matching_tokens_and_announces_only_those()
    {
        await _service.Observe("a", "Peanut");
        await _service.Observe("b", "Qwerty");
        _service.Sent.Clear();

        await _service.Do<ThemeEditor>(e => e.CreateAsync("nuts", Details("Nuts", "peanut"), default));

        Assert.Equal(("a", "nuts"), (Assert.Single(_service.Sent).TokenAddress, _service.Sent[0].ThemeSlug));
    }

    [Fact]
    public async Task Changing_keywords_moves_tokens_in_and_out()
    {
        await _service.Observe("a", "Pepe");
        await _service.Observe("b", "Kermit");
        await _service.Observe("c", "Cat");
        _service.Sent.Clear();

        await _service.Do<ThemeEditor>(e => e.UpdateAsync("frogs", new("Frogs", "🐸", "", ["kermit"]), default));

        Assert.Equal([("a", "unsorted"), ("b", "frogs")],
            _service.Sent.Select(e => (e.TokenAddress, e.ThemeSlug)).Order());
    }

    [Fact]
    public async Task A_new_name_is_announced_for_the_tokens_in_the_theme_but_a_description_is_not()
    {
        await _service.Observe("a", "Pepe");
        await _service.Observe("b", "Cat");
        _service.Sent.Clear();
        var frogs = (await Themes()).Single(t => t.Slug == "frogs");

        await _service.Do<ThemeEditor>(e => e.UpdateAsync("frogs", new("Frogs", "🐸", "Changed", frogs.Keywords), default));
        Assert.Empty(_service.Sent);

        await _service.Do<ThemeEditor>(e => e.UpdateAsync("frogs", new("Toads", "🐸", "", frogs.Keywords), default));
        Assert.Equal(("a", "Toads"), (Assert.Single(_service.Sent).TokenAddress, _service.Sent[0].ThemeName));
    }

    [Fact]
    public async Task Deleting_a_theme_re_sorts_its_tokens_even_manual_ones()
    {
        await _service.Observe("a", "Pepe the Cat");
        await _service.Observe("b", "Dog");
        await _service.Assign("a", "frogs");
        await _service.Assign("b", "frogs");
        _service.Sent.Clear();

        await _service.Do<ThemeEditor>(e => e.DeleteAsync("frogs", default));

        Assert.Equal([("a", "cat"), ("b", "dog")], _service.Sent.Select(e => (e.TokenAddress, e.ThemeSlug)).Order());
    }

    [Fact]
    public async Task Unsorted_stays_and_has_no_keywords()
    {
        await Assert.ThrowsAsync<ConflictException>(
            () => _service.Do<ThemeEditor>(e => e.DeleteAsync("unsorted", default)));
        await Assert.ThrowsAsync<ConflictException>(
            () => _service.Do<ThemeEditor>(e => e.UpdateAsync("unsorted", Details("Rest", "cat"), default)));
    }

    [Theory]
    [InlineData("cat")]
    [InlineData("status")]
    public async Task Taken_slugs_are_refused(string slug) => await Assert.ThrowsAsync<ConflictException>(
        () => _service.Do<ThemeEditor>(e => e.CreateAsync(slug, Details("X", "x"), default)));

    private static ThemeDetails Details(string name, params string[] keywords) => new(name, "🌊", "", keywords);

    private Task<List<Theme>> Themes() => _service.Get<IThemeRepository, List<Theme>>(r => r.ListAsync(default));
}

using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application;

/// <summary>Creates, changes and deletes themes, and re-sorts the tokens this affects.</summary>
public sealed class ThemeEditor(
    IThemeRepository themes,
    ITokenRepository tokens,
    ThemeSorter sorter,
    IChangePublisher publisher)
{
    // GET /api/themes/status is taken.
    private const string ReservedSlug = "status";

    public async Task CreateAsync(string slug, ThemeDetails details, CancellationToken cancellationToken)
    {
        var all = await themes.ListAsync(cancellationToken);
        if (slug == ReservedSlug || all.Any(t => t.Slug == slug))
        {
            throw new ConflictException($"The slug '{slug}' is already taken.");
        }

        var theme = new Theme(slug, details);
        themes.Add(theme);
        all.Add(theme);
        await publisher.SaveAndAnnounceAsync(await ResortAsync(all, cancellationToken), all, cancellationToken);
    }

    public async Task UpdateAsync(string slug, ThemeDetails details, CancellationToken cancellationToken)
    {
        var all = await themes.ListAsync(cancellationToken);
        var theme = Find(all, slug);
        if (theme.IsUnsorted && details.Keywords.Count > 0)
        {
            throw new ConflictException("'unsorted' holds what fits nowhere, so it can't have keywords.");
        }

        var (oldName, oldIcon, oldKeywords) = (theme.Name, theme.Icon, theme.Keywords);
        theme.Update(details);

        var changed = oldKeywords.ToHashSet().SetEquals(theme.Keywords)
            ? []
            : await ResortAsync(all, cancellationToken);

        // The event carries the theme's name and icon, so a new look is news for every token in it.
        if (theme.Name != oldName || theme.Icon != oldIcon)
        {
            var inTheme = (await tokens.ListAsync(cancellationToken)).Where(t => t.ThemeSlug == slug);
            changed = [.. changed.Union(inTheme)];
        }

        await publisher.SaveAndAnnounceAsync(changed, all, cancellationToken);
    }

    public async Task DeleteAsync(string slug, CancellationToken cancellationToken)
    {
        var all = await themes.ListAsync(cancellationToken);
        var theme = Find(all, slug);
        if (theme.IsUnsorted)
        {
            throw new ConflictException("'unsorted' holds what fits nowhere, so it can't be deleted.");
        }

        themes.Remove(theme);
        all.Remove(theme);
        await publisher.SaveAndAnnounceAsync(await ResortAsync(all, cancellationToken), all, cancellationToken);
    }

    private static Theme Find(List<Theme> themes, string slug) =>
        themes.Find(t => t.Slug == slug) ?? throw new NotFoundException($"There is no theme '{slug}'.");

    private async Task<List<TokenAssignment>> ResortAsync(List<Theme> all, CancellationToken cancellationToken) =>
        [.. (await tokens.ListAsync(cancellationToken)).Where(token => sorter.Sort(token, all))];
}

using System.Text.RegularExpressions;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application;

/// <summary>Turns a suggested word into a theme.</summary>
public sealed partial class SuggestionAccepter(ThemeSuggester suggester, ThemeEditor editor)
{
    /// <returns>The new theme's slug.</returns>
    public async Task<string> AcceptAsync(string word, string name, string icon, CancellationToken cancellationToken)
    {
        var suggestion = (await suggester.SuggestAsync(cancellationToken)).FirstOrDefault(s => s.Word == word)
                         ?? throw new NotFoundException($"'{word}' is not suggested (any more).");

        // Words can be in any script, slugs can't.
        var slug = new[] { suggestion.Word, NotSlugCharacters().Replace(name.ToLowerInvariant(), "-").Trim('-') }
                       .FirstOrDefault(candidate => Regex.IsMatch(candidate, Theme.SlugPattern))
                   ?? throw new ConflictException("Pick a name with some letters from a to z, for the theme's address.");

        var details = new ThemeDetails(name, icon, $"Tokens with \"{suggestion.Word}\" in their name.", [suggestion.Word]);
        await editor.CreateAsync(slug, details, cancellationToken);
        return slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotSlugCharacters();
}

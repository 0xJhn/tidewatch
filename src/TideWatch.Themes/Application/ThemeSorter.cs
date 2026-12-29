using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application;

/// <summary>Decides which theme a token belongs in right now.</summary>
public sealed class ThemeSorter(IEnumerable<IThemeClassifier> classifiers, TimeProvider clock)
{
    /// <returns>Whether the token's assignment changed.</returns>
    public bool Sort(TokenAssignment token, IReadOnlyCollection<Theme> themes)
    {
        var themeExists = themes.Any(t => t.Slug == token.ThemeSlug);
        if (token.IsManual && themeExists)
        {
            return false;
        }

        foreach (var classifier in classifiers)
        {
            if (classifier.Classify(token, themes) is { } slug)
            {
                return token.AssignTo(slug, classifier.Method, clock.GetUtcNow());
            }
        }

        // Copilot is asked only once per token, so its answer stays until something better turns up.
        if (token.Method == AssignmentMethod.Copilot && themeExists)
        {
            return false;
        }

        return token.AssignTo(Theme.UnsortedSlug, AssignmentMethod.Keyword, clock.GetUtcNow());
    }
}

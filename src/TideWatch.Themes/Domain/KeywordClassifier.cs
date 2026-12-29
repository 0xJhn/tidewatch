namespace TideWatch.Themes.Domain;

/// <summary>
/// Picks the theme with the most keywords in the name or symbol, then the most in the description,
/// then the first slug in alphabetical order.
/// </summary>
public sealed class KeywordClassifier : IThemeClassifier
{
    public AssignmentMethod Method => AssignmentMethod.Keyword;

    public string? Classify(TokenAssignment token, IReadOnlyCollection<Theme> themes)
    {
        var name = Words.In(token.Name);
        var symbol = Words.In(token.Symbol);
        var description = Words.InProse(token.Description);

        return themes
            .Select(theme => (
                theme.Slug,
                InTitle: theme.Keywords.Count(k => name.Contain(k) || symbol.Contain(k)),
                InDescription: theme.Keywords.Count(description.Contain)))
            .Where(score => score.InTitle + score.InDescription > 0)
            .OrderByDescending(score => score.InTitle)
            .ThenByDescending(score => score.InDescription)
            .ThenBy(score => score.Slug, StringComparer.Ordinal)
            .Select(score => score.Slug)
            .FirstOrDefault();
    }
}

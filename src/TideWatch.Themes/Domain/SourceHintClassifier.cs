namespace TideWatch.Themes.Domain;

/// <summary>Trusts the category DEX Screener gives a token, when we have a theme for it.</summary>
public sealed class SourceHintClassifier : IThemeClassifier
{
    // Only the hints whose name differs from our theme's slug.
    private static readonly Dictionary<string, string> Merged = new(StringComparer.OrdinalIgnoreCase)
    {
        ["internet-animals"] = "animals",
        ["knockoff-legends"] = "classic-memes",
        ["meme-hall-of-fame"] = "classic-memes",
        ["slang"] = "brainrot",
        ["tiktok"] = "brainrot",
        ["trump"] = "politics",
    };

    public AssignmentMethod Method => AssignmentMethod.SourceHint;

    public string? Classify(TokenAssignment token, IReadOnlyCollection<Theme> themes)
    {
        if (token.ThemeHint is not { Length: > 0 } hint)
        {
            return null;
        }

        return Find(hint, themes) ?? (Merged.TryGetValue(hint, out var slug) ? Find(slug, themes) : null);
    }

    private static string? Find(string slug, IReadOnlyCollection<Theme> themes) =>
        themes.FirstOrDefault(t => !t.IsUnsorted && t.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase))?.Slug;
}

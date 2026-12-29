namespace TideWatch.Themes.Domain;

/// <summary>One way to find a token's theme on the spot. Classifiers are tried in the order they are registered.</summary>
public interface IThemeClassifier
{
    AssignmentMethod Method { get; }

    /// <returns>The slug of one of <paramref name="themes"/>, or null when this classifier has no opinion.</returns>
    string? Classify(TokenAssignment token, IReadOnlyCollection<Theme> themes);
}

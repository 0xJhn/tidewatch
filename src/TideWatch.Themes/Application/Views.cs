using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application;

public sealed record Page<T>(IReadOnlyList<T> Items, int Total);

public sealed record ThemeResponse(
    string Slug, string Name, string Icon, string Description, IReadOnlyList<string> Keywords, bool IsBuiltIn, int TokenCount)
{
    public static ThemeResponse From(Theme theme, int tokenCount) => new(
        theme.Slug, theme.Name, theme.Icon, theme.Description, theme.Keywords, theme.IsBuiltIn, tokenCount);
}

public sealed record AssignmentResponse(
    string TokenAddress, string Name, string Symbol, string ThemeSlug, AssignmentMethod Method, DateTimeOffset AssignedAt)
{
    public static AssignmentResponse From(TokenAssignment token) => new(
        token.TokenAddress, token.Name, token.Symbol, token.ThemeSlug, token.Method, token.AssignedAt);
}

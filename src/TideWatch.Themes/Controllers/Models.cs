using System.ComponentModel.DataAnnotations;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Controllers;

public sealed record StatusResponse(int Assigned, int Unsorted, CopilotStatusResponse Copilot);

public sealed record CopilotStatusResponse(bool Enabled, int PromptsToday, int DailyLimit, string? LastError);

public sealed record UpdateThemeRequest(
    [Required, StringLength(60)] string Name,
    [Required, StringLength(16)] string Icon,
    [StringLength(300)] string? Description,
    [MaxLength(60), Keywords] IReadOnlyList<string>? Keywords)
{
    public ThemeDetails ToDetails() => new(Name, Icon, Description ?? "", Keywords ?? []);
}

public sealed record CreateThemeRequest(
    [Required, StringLength(60), RegularExpression(Theme.SlugPattern, ErrorMessage = "Use a-z, 0-9 and single dashes.")]
    string Slug,
    [Required, StringLength(60)] string Name,
    [Required, StringLength(16)] string Icon,
    [StringLength(300)] string? Description,
    [MaxLength(60), Keywords] IReadOnlyList<string>? Keywords)
{
    public ThemeDetails ToDetails() => new(Name, Icon, Description ?? "", Keywords ?? []);
}

public sealed record AssignThemeRequest([Required] string ThemeSlug);

public sealed record AcceptSuggestionRequest(
    [Required, StringLength(60)] string Name,
    [Required, StringLength(16)] string Icon);

/// <summary>Every keyword needs a letter or digit, and a sensible length.</summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class KeywordsAttribute() : ValidationAttribute("Keywords need 1 to 40 characters, with a letter or digit.")
{
    public override bool IsValid(object? value) =>
        value is not IEnumerable<string?> keywords
        || keywords.All(k => k is { Length: <= 40 } && Words.Normalize(k).Length > 0);
}

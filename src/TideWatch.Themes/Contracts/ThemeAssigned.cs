using TideWatch.Themes.Domain;
using Wolverine.Attributes;

namespace TideWatch.Themes.Contracts;

[MessageIdentity("tidewatch.theme-assigned")]
public sealed record ThemeAssigned(
    string TokenAddress,
    string ThemeSlug,
    string ThemeName,
    string? ThemeIcon,
    AssignmentMethod Method,
    DateTimeOffset AssignedAt);

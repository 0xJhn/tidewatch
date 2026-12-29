using Wolverine.Attributes;

namespace TideWatch.Radar.Contracts;

[MessageIdentity("tidewatch.theme-assigned")]
public sealed record ThemeAssigned(
    string TokenAddress,
    string ThemeSlug,
    string ThemeName,
    string? ThemeIcon,
    DateTimeOffset AssignedAt);

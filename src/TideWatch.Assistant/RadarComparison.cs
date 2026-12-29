using System.Text.Json;

namespace TideWatch.Assistant;

public sealed record ThemeMoment(string? Stage, double? Growth, double TrustedVolumeH1);

public sealed record ThemeChange(string Slug, string Name, ThemeMoment? Before, ThemeMoment? Now);

/// <param name="ComparedWith">The recorded moment used as "before", or null when history doesn't go back that far.</param>
public sealed record RadarChanges(
    DateTimeOffset Since, DateTimeOffset? ComparedWith, IReadOnlyList<ThemeChange> Themes, IReadOnlyList<JsonElement> Signals);

public static class RadarComparison
{
    public static RadarChanges Compare(JsonElement? before, JsonElement now, JsonElement signals, DateTimeOffset since)
    {
        var old = Themes(before);
        var current = Themes(now);
        var changes = current.Keys.Union(old.Keys)
            .Select(slug => new ThemeChange(
                slug,
                (current.TryGetValue(slug, out var row) ? row : old[slug]).GetProperty("name").GetString()!,
                Moment(old, slug),
                Moment(current, slug)))
            .OrderByDescending(c => Math.Abs((c.Now?.TrustedVolumeH1 ?? 0) - (c.Before?.TrustedVolumeH1 ?? 0)))
            .ToList();
        var recent = signals.GetProperty("items").EnumerateArray()
            .Where(s => s.GetProperty("at").GetDateTimeOffset() >= since)
            .ToList();
        return new(since, before?.GetProperty("asOf").GetDateTimeOffset(), changes, recent);
    }

    private static Dictionary<string, JsonElement> Themes(JsonElement? view) =>
        view?.GetProperty("themes").EnumerateArray().ToDictionary(t => t.GetProperty("slug").GetString()!) ?? [];

    private static ThemeMoment? Moment(Dictionary<string, JsonElement> themes, string slug)
    {
        if (!themes.TryGetValue(slug, out var row))
        {
            return null;
        }

        var growth = row.GetProperty("growth");
        return new(
            row.GetProperty("stage").GetString(),
            growth.ValueKind == JsonValueKind.Null ? null : growth.GetDouble(),
            row.GetProperty("trustedVolumeH1").GetDouble());
    }
}

namespace TideWatch.Themes.Domain;

/// <summary>The parts of a theme its owner can edit.</summary>
public sealed record ThemeDetails(string Name, string Icon, string Description, IReadOnlyCollection<string> Keywords);

public sealed class Theme
{
    public const string UnsortedSlug = "unsorted";
    public const string SlugPattern = "^[a-z0-9]+(-[a-z0-9]+)*$";

    private Theme() { }

    public Theme(string slug, ThemeDetails details, bool isBuiltIn = false)
    {
        Slug = slug;
        IsBuiltIn = isBuiltIn;
        Update(details);
    }

    public string Slug { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Icon { get; private set; } = "";
    public string Description { get; private set; } = "";
    public List<string> Keywords { get; private set; } = [];
    public bool IsBuiltIn { get; private set; }

    public bool IsUnsorted => Slug == UnsortedSlug;

    public void Update(ThemeDetails details)
    {
        Name = details.Name.Trim();
        Icon = details.Icon.Trim();
        Description = details.Description.Trim();
        Keywords = [.. details.Keywords.Select(Words.Normalize).Where(k => k.Length > 0).Distinct()];
    }
}

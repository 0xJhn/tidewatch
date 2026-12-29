namespace TideWatch.Flow.Domain.Narratives;

/// <summary>Which theme a coin belongs to, as told by the themes service.</summary>
public sealed class ThemeLabel(string coinAddress)
{
    public const string Unsorted = "unsorted";

    public string CoinAddress { get; private set; } = coinAddress;
    public string Slug { get; private set; } = Unsorted;
    public string Name { get; private set; } = "";
    public string? Icon { get; private set; }
    public DateTimeOffset AssignedAt { get; private set; }

    /// <summary>Events can arrive out of order, so an older one changes nothing.</summary>
    public void Assign(string slug, string name, string? icon, DateTimeOffset at)
    {
        if (at < AssignedAt)
        {
            return;
        }

        (Slug, Name, Icon, AssignedAt) = (slug, name, icon, at);
    }
}

namespace TideWatch.Flow.Domain;

/// <summary>The middle value. One coin that went up a thousandfold can't bend it, unlike an average.</summary>
public static class Middle
{
    public static decimal? Of(IEnumerable<decimal?> values)
    {
        var known = values.OfType<decimal>().Order().ToList();
        return known.Count == 0 ? null : (known[(known.Count - 1) / 2] + known[known.Count / 2]) / 2;
    }
}

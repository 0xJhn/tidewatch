namespace TideWatch.Radar.Domain;

public static class MedianExtensions
{
    /// <summary>Null when there are no values.</summary>
    public static double? Median(this IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        if (sorted.Count == 0)
        {
            return null;
        }

        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}

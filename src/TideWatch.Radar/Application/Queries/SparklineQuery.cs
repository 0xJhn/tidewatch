using Microsoft.EntityFrameworkCore;

namespace TideWatch.Radar.Application.Queries;

/// <summary>Trusted volume leading up to a moment, thinned out to a line of at most 24 points.</summary>
public sealed class SparklineQuery(IRadarRecords records)
{
    private const int MaxPoints = 24;
    private static readonly TimeSpan Window = TimeSpan.FromHours(6);

    /// <param name="slug">Null for all themes.</param>
    public async Task<SparklineSet> GetAsync(DateTimeOffset at, string? slug, CancellationToken cancellationToken)
    {
        var since = at - Window;
        var points = records.ThemeSnapshots.Where(t => t.At > since && t.At <= at);
        if (slug is not null)
        {
            points = points.Where(t => t.Slug == slug);
        }

        var volumes = await points
            .OrderBy(t => t.At)
            .Select(t => new { t.Slug, t.TrustedVolumeH1 })
            .ToListAsync(cancellationToken);
        return new SparklineSet(volumes
            .GroupBy(v => v.Slug)
            .ToDictionary(g => g.Key, g => Thin([.. g.Select(v => v.TrustedVolumeH1)])));
    }

    /// <summary>Evenly spaced points. Always keeps the first and the last.</summary>
    public static IReadOnlyList<double> Thin(IReadOnlyList<double> values) => values.Count <= MaxPoints
        ? values
        : [.. Enumerable.Range(0, MaxPoints).Select(i => values[i * (values.Count - 1) / (MaxPoints - 1)])];
}

public sealed class SparklineSet(IReadOnlyDictionary<string, IReadOnlyList<double>> bySlug)
{
    public IReadOnlyList<double> this[string slug] => bySlug.GetValueOrDefault(slug, []);
}

using Microsoft.EntityFrameworkCore;
using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Application.Queries;

public sealed class ThemeDetailQuery(IRadarRecords records, SparklineQuery sparklines, TimeProvider clock)
{
    /// <returns>Null when the theme is not on the radar at that moment.</returns>
    public async Task<ThemeDetail?> GetAsync(
        string slug, DateTimeOffset? at, int hours, CancellationToken cancellationToken)
    {
        var asked = at ?? clock.GetUtcNow();
        var moment = await records.Moments
            .Where(m => m.At <= asked)
            .OrderByDescending(m => m.At)
            .Select(m => (DateTimeOffset?)m.At)
            .FirstOrDefaultAsync(cancellationToken);
        if (moment is not { } asOf)
        {
            return null;
        }

        var snapshot = records.ThemeSnapshots.Where(t => t.At == asOf && t.Slug == slug);
        var row = await snapshot.Select(ThemeRowProjection.FromSnapshot).FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var packed = await snapshot.Select(t => t.TopTokens).FirstAsync(cancellationToken);
        var lines = await sparklines.GetAsync(asOf, slug, cancellationToken);
        return new ThemeDetail(
            row with { Sparkline = lines[slug] },
            asOf,
            await GetHistoryAsync(slug, asOf, hours, cancellationToken),
            await NameTokensAsync(PackedTokens.Unpack(packed), cancellationToken));
    }

    private Task<List<HistoryPoint>> GetHistoryAsync(
        string slug, DateTimeOffset asOf, int hours, CancellationToken cancellationToken)
    {
        var since = asOf.AddHours(-hours);
        return records.ThemeSnapshots
            .Where(t => t.Slug == slug && t.At >= since && t.At <= asOf)
            .OrderBy(t => t.At)
            .Select(t => new HistoryPoint(t.At, t.RawVolumeH1, t.TrustedVolumeH1, t.Growth, t.Stage))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<TokenRow>> NameTokensAsync(
        IReadOnlyList<TokenReading> readings, CancellationToken cancellationToken)
    {
        var addresses = readings.Select(r => r.Address).ToList();
        var profiles = await records.Tokens
            .Where(t => addresses.Contains(t.Address))
            .Select(t => new { t.Address, t.Name, t.Symbol, t.ImageUrl, t.Url })
            .ToDictionaryAsync(t => t.Address, cancellationToken);

        return [.. readings.Select(r =>
        {
            var profile = profiles.GetValueOrDefault(r.Address);
            return new TokenRow(
                r.Address, profile?.Name ?? "", profile?.Symbol ?? "", profile?.ImageUrl, profile?.Url ?? "",
                r.PriceUsd, r.VolumeH1, r.LiquidityUsd, r.MarketCapUsd, r.PriceChangeH1, r.PriceChangeH24,
                r.AgeHours, r.Suspicion, r.Flags);
        })];
    }
}

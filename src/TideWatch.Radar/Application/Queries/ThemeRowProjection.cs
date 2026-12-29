using System.Linq.Expressions;
using TideWatch.Radar.Domain.Themes;

namespace TideWatch.Radar.Application.Queries;

public static class ThemeRowProjection
{
    /// <summary>Runs in the database, so the tokens stored with each snapshot are not read for nothing.</summary>
    public static readonly Expression<Func<ThemeSnapshot, ThemeRow>> FromSnapshot = t => new ThemeRow(
        t.Slug,
        t.Name,
        t.Icon,
        t.Stage,
        t.Reason,
        t.RawVolumeH1,
        t.TrustedVolumeH1,
        t.NormalVolumeH1,
        t.Growth,
        t.TokensRising,
        t.TokenCount,
        t.NewTokensH24,
        t.TopTokenShare,
        t.MedianPriceChangeH1);
}

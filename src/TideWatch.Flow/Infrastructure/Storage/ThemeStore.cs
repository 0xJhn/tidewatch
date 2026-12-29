using Microsoft.EntityFrameworkCore;
using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Narratives;

namespace TideWatch.Flow.Infrastructure.Storage;

public sealed class ThemeStore(FlowDbContext context) : IThemeStore
{
    public async Task<IReadOnlyDictionary<string, ThemeLabel>> GetAllAsync(CancellationToken cancellationToken) =>
        await context.Themes.AsNoTracking().ToDictionaryAsync(t => t.CoinAddress, cancellationToken);

    public async Task AssignAsync(
        string coin, string slug, string name, string? icon, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var label = await context.Themes.FindAsync([coin], cancellationToken) ?? context.Themes.Add(new ThemeLabel(coin)).Entity;
        label.Assign(slug, name, icon, at);
        await context.SaveChangesAsync(cancellationToken);
    }
}

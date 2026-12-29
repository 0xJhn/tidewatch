using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TideWatch.Themes.Infrastructure;

/// <summary>Lets dotnet-ef generate Postgres migrations. It never connects.</summary>
public sealed class ThemesDbContextFactory : IDesignTimeDbContextFactory<ThemesDbContext>
{
    public ThemesDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ThemesDbContext>().UseNpgsql("Host=design-time-only").Options);
}

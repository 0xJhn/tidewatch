using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TideWatch.Radar.Infrastructure;

/// <summary>Lets dotnet-ef generate Postgres migrations. It never connects.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<RadarDbContext>
{
    public RadarDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<RadarDbContext>().UseNpgsql("Host=design-time-only").Options);
}

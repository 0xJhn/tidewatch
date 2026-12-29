using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TideWatch.Discovery.Infrastructure;

/// <summary>Only used by dotnet-ef to write migrations. It never connects.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<DiscoveryDbContext>
{
    public DiscoveryDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<DiscoveryDbContext>().UseNpgsql("Host=design-time").Options);
}

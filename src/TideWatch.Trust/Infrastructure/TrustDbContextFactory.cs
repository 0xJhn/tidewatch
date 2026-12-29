using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TideWatch.Trust.Infrastructure;

/// <summary>Only used by dotnet-ef to generate migrations. It never connects.</summary>
public sealed class TrustDbContextFactory : IDesignTimeDbContextFactory<TrustDbContext>
{
    public TrustDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TrustDbContext>().UseNpgsql("Host=design-time-only").Options);
}

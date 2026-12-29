using Microsoft.EntityFrameworkCore;
using TideWatch.Discovery.Domain;

namespace TideWatch.Discovery.Infrastructure;

public sealed class DiscoveryDbContext(DbContextOptions<DiscoveryDbContext> options) : DbContext(options)
{
    public DbSet<Token> Tokens => Set<Token>();
    public DbSet<MarketSnapshot> Snapshots => Set<MarketSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Token>().HasKey(t => t.Address);

        // No foreign key: snapshots of a dropped token simply expire.
        modelBuilder.Entity<MarketSnapshot>(snapshot =>
        {
            snapshot.HasKey(s => new { s.TokenAddress, s.TakenAt });
            snapshot.HasIndex(s => s.TakenAt);
        });
    }
}

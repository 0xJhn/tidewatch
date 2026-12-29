using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Design;
using TideWatch.Flow.Domain.Alerts;
using TideWatch.Flow.Domain.Narratives;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;

namespace TideWatch.Flow.Infrastructure.Storage;

public sealed class FlowDbContext(DbContextOptions<FlowDbContext> options) : DbContext(options)
{
    public DbSet<Trade> Trades => Set<Trade>();
    public DbSet<Trader> Traders => Set<Trader>();
    public DbSet<ThemeLabel> Themes => Set<ThemeLabel>();
    public DbSet<FlowAlert> Alerts => Set<FlowAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var trade = modelBuilder.Entity<Trade>();
        trade.HasIndex(t => t.At);
        trade.Property(t => t.Kind).HasConversion<string>();
        trade.Property(t => t.Side).HasConversion<string>();

        var trader = modelBuilder.Entity<Trader>();
        trader.HasKey(t => t.Wallet);
        trader.HasIndex(t => t.LastTradeAt);
        trader.Property(t => t.Kind).HasConversion<string>();
        trader.OwnsOne(t => t.Stats);

        modelBuilder.Entity<ThemeLabel>().HasKey(t => t.CoinAddress);

        var alert = modelBuilder.Entity<FlowAlert>();
        alert.HasIndex(a => a.At);
        alert.HasIndex(a => a.NextGradeAt);
        alert.Property(a => a.State).HasConversion<string>();
        // The in-memory provider has no JSON columns, so the outcomes are converted by hand.
        alert.Property(a => a.Outcomes).HasConversion(
            outcomes => JsonSerializer.Serialize(outcomes, JsonSerializerOptions.Web),
            json => JsonSerializer.Deserialize<AlertOutcome[]>(json, JsonSerializerOptions.Web)!,
            new ValueComparer<IReadOnlyList<AlertOutcome>>(
                (a, b) => a!.SequenceEqual(b!),
                outcomes => outcomes.Aggregate(0, HashCode.Combine),
                outcomes => outcomes));
    }
}

/// <summary>Only used by dotnet-ef to generate migrations. It never connects.</summary>
public sealed class FlowDbContextFactory : IDesignTimeDbContextFactory<FlowDbContext>
{
    public FlowDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<FlowDbContext>().UseNpgsql("Host=design-time-only").Options);
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TideWatch.Radar.Domain.Signals;
using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Themes;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Infrastructure;

public sealed class RadarDbContext(DbContextOptions<RadarDbContext> options) : DbContext(options)
{
    private const string Version = "Version";

    public DbSet<TrackedToken> Tokens => Set<TrackedToken>();
    public DbSet<RadarMoment> Moments => Set<RadarMoment>();
    public DbSet<ThemeSnapshot> ThemeSnapshots => Set<ThemeSnapshot>();
    public DbSet<Signal> Signals => Set<Signal>();

    /// <summary>Two messages may change one token at once. The version makes the slower one fail and retry.</summary>
    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        foreach (var token in ChangeTracker.Entries<TrackedToken>().Where(e => e.State == EntityState.Modified))
        {
            var version = token.Property<int>(Version);
            version.CurrentValue = version.OriginalValue + 1;
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        // Npgsql only accepts UTC, and this covers query parameters too.
        configuration.Properties<DateTimeOffset>().HaveConversion<UtcConverter>();
        configuration.Properties<Stage>().HaveConversion<string>();
        configuration.Properties<Suspicion>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<TrackedToken>(token =>
        {
            token.HasKey(t => t.Address);
            token.Property<int>(Version).IsConcurrencyToken();
            token.Property(t => t.Flags).StoredAsJson();
            token.HasIndex(t => t.MarketAt);
        });

        model.Entity<RadarMoment>(moment =>
        {
            moment.HasKey(m => m.At);
            moment.HasIndex(m => m.KeepUntil);
            moment.HasMany(m => m.Themes).WithOne().HasForeignKey(t => t.At).OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<ThemeSnapshot>(theme =>
        {
            theme.HasKey(t => new { t.At, t.Slug });
            theme.HasIndex(t => new { t.Slug, t.At });
        });

        model.Entity<Signal>(signal =>
        {
            signal.Property(s => s.Id).ValueGeneratedNever();
            signal.HasIndex(s => s.At);
            signal.Property(s => s.Prices).StoredAsJson();
            signal.Property(s => s.LeaderPrices).StoredAsJson();
            signal.HasMany(s => s.Outcomes).WithOne().HasForeignKey("SignalId").OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<SignalOutcome>(outcome =>
        {
            outcome.HasKey("SignalId", nameof(SignalOutcome.HorizonHours));
            outcome.HasIndex(o => new { o.ClosedAt, o.DueAt });
        });
    }

    private sealed class UtcConverter() : ValueConverter<DateTimeOffset, DateTimeOffset>(
        value => value.ToUniversalTime(), value => value);
}

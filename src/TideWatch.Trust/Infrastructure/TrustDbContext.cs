using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Infrastructure;

public sealed class TrustDbContext(DbContextOptions<TrustDbContext> options) : DbContext(options)
{
    public DbSet<TokenTrust> Tokens => Set<TokenTrust>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var token = modelBuilder.Entity<TokenTrust>();
        token.HasKey(t => t.TokenAddress);
        token.OwnsOne(t => t.Market);
        token.OwnsOne(t => t.Traders);
        token.OwnsOne(t => t.Insiders);
        token.OwnsOne(t => t.Wash);
        token.Property(t => t.Suspicion).HasConversion<string>();
        token.Property(t => t.Version).IsConcurrencyToken();
        // The in-memory provider has no JSON columns, so the flags are converted by hand.
        token.Property(t => t.Flags).HasConversion(
            flags => JsonSerializer.Serialize(flags, JsonSerializerOptions.Web),
            json => JsonSerializer.Deserialize<Flag[]>(json, JsonSerializerOptions.Web)!,
            new ValueComparer<IReadOnlyList<Flag>>(
                (a, b) => a!.SequenceEqual(b!),
                flags => flags.Aggregate(0, HashCode.Combine),
                flags => flags));
    }
}

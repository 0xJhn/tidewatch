using Microsoft.EntityFrameworkCore;
using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Infrastructure;

public sealed class ThemesDbContext(DbContextOptions<ThemesDbContext> options) : DbContext(options)
{
    private const string Revision = nameof(Revision);

    public DbSet<Theme> Themes => Set<Theme>();
    public DbSet<TokenAssignment> Tokens => Set<TokenAssignment>();
    public DbSet<CopilotUsage> CopilotUsage => Set<CopilotUsage>();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        foreach (var token in ChangeTracker.Entries<TokenAssignment>().Where(e => e.State == EntityState.Modified))
        {
            var revision = token.Property<int>(Revision);
            revision.CurrentValue = revision.OriginalValue + 1;
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Theme>(theme =>
        {
            theme.HasKey(t => t.Slug);
            theme.Ignore(t => t.IsUnsorted);
            theme.HasData(BuiltInThemes.All);
        });

        model.Entity<TokenAssignment>(token =>
        {
            token.HasKey(t => t.TokenAddress);
            token.Ignore(t => t.IsManual);
            token.Property(t => t.Method).HasConversion<string>();
            token.HasOne<Theme>().WithMany().HasForeignKey(t => t.ThemeSlug).OnDelete(DeleteBehavior.Restrict);
            token.HasIndex(t => t.LastSeenAt);

            // Without this, sorting a token could overwrite a manual choice made at the same moment.
            token.Property<int>(Revision).IsConcurrencyToken();
        });

        model.Entity<CopilotUsage>(usage =>
        {
            usage.HasKey(u => u.Day);
            usage.Property(u => u.Prompts).IsConcurrencyToken();
        });
    }
}

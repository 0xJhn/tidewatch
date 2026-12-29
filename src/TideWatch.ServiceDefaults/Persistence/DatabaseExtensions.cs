using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace TideWatch.ServiceDefaults.Persistence;

public static class DatabaseExtensions
{
    /// <summary>Registers a service's own database. Switch with Database:Provider = InMemory | Postgres.</summary>
    public static IHostApplicationBuilder AddTideWatchDatabase<TContext>(
        this IHostApplicationBuilder builder, string databaseName) where TContext : DbContext
    {
        var options = DatabaseOptions.From(builder.Configuration);

        if (options.Provider == DatabaseProvider.Postgres)
        {
            builder.Services.AddDbContext<TContext>(o => o.UseNpgsql(options.RequireConnectionString()));
            builder.Services.AddScoped<IEventOutbox<TContext>, TransactionalEventOutbox<TContext>>();
        }
        else
        {
            builder.Services.AddDbContext<TContext>(o => o.UseInMemoryDatabase(databaseName));
            builder.Services.AddScoped<IEventOutbox<TContext>, DirectEventOutbox<TContext>>();
        }

        return builder;
    }

    /// <summary>Applies migrations (Postgres) or seed data (in memory) before the service takes traffic.</summary>
    public static async Task InitializeDatabaseAsync<TContext>(this IHost host) where TContext : DbContext
    {
        await using var scope = host.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<TContext>().Database;
        if (database.IsRelational())
        {
            await database.MigrateAsync();
        }
        else
        {
            await database.EnsureCreatedAsync();
        }
    }
}

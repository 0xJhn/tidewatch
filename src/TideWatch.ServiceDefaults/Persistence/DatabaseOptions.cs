using Microsoft.Extensions.Configuration;

namespace TideWatch.ServiceDefaults.Persistence;

public enum DatabaseProvider
{
    /// <summary>Nothing to install, but all data is lost when the service stops.</summary>
    InMemory,
    Postgres,
}

public sealed record DatabaseOptions(DatabaseProvider Provider, string? ConnectionString)
{
    public static DatabaseOptions From(IConfiguration configuration) => new(
        configuration.GetValue("Database:Provider", DatabaseProvider.InMemory),
        configuration.GetConnectionString("database"));

    public string RequireConnectionString() =>
        ConnectionString ?? throw new InvalidOperationException("ConnectionStrings:database is required for Postgres.");
}

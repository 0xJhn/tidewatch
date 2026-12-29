using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TideWatch.Radar.Application.Queries;
using TideWatch.Radar.Infrastructure;

namespace TideWatch.Radar.Tests;

/// <summary>
/// Runs every read against the Npgsql provider without a server: each query must translate to SQL,
/// and then finds nothing. It does not prove that Postgres accepts the SQL.
/// </summary>
public class PostgresQueryTests
{
    private readonly NoServer _server = new();
    private readonly FakeClock _clock = new();

    [Fact]
    public async Task Every_query_translates_to_sql()
    {
        await using var context = new RadarDbContext(
            new DbContextOptionsBuilder<RadarDbContext>().UseNpgsql("Host=nowhere").AddInterceptors(_server).Options);
        var at = _clock.Now.ToOffset(TimeSpan.FromHours(2));
        var records = new RadarRecords(context);
        var sparklines = new SparklineQuery(records);

        await new TokenStore(context).GetFreshAsync(at, default);
        await new TokenStore(context).GetThemesAsync(default);
        await new TokenStore(context).ApplyAsync([], default);
        await new SnapshotStore(context).GetPreviousAsync(default);
        await new SnapshotStore(context).GetVolumesBySlugAsync(at, default);
        await new SnapshotStore(context).DeleteExpiredAsync(at, default);
        await new SignalStore(context).GetDueAsync(at, default);
        await sparklines.GetAsync(at, "ai", default);
        await new RadarQuery(records, sparklines, _clock).GetAsync(at, default);
        await new ThemeDetailQuery(records, sparklines, _clock).GetAsync("ai", at, 24, default);
        await new ReportCardQuery(records).GetAsync(default);
        await context.ThemeSnapshots.Select(ThemeRowProjection.FromSnapshot).ToListAsync();
        await context.Signals.Include(s => s.Outcomes).OrderByDescending(s => s.At).Skip(1).Take(2).ToListAsync();
        await context.Moments.Select(m => (DateTimeOffset?)m.At).OrderBy(m => m).FirstOrDefaultAsync();

        Assert.Equal(14, _server.Commands);
    }

    private sealed class NoServer : DbCommandInterceptor, IDbConnectionInterceptor
    {
        public int Commands { get; private set; }

        public ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection, ConnectionEventData eventData, InterceptionResult result,
            CancellationToken cancellationToken = default) => new(InterceptionResult.Suppress());

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Commands++;
            Assert.All(
                command.Parameters.Cast<DbParameter>().Select(p => p.Value).OfType<DateTimeOffset>(),
                value => Assert.Equal(TimeSpan.Zero, value.Offset));
            return new(InterceptionResult<DbDataReader>.SuppressWithResult(new DataTable().CreateDataReader()));
        }
    }
}

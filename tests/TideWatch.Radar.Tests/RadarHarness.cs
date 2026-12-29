using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TideWatch.Radar.Application;
using TideWatch.Radar.Application.Commands;
using TideWatch.Radar.Application.Queries;
using TideWatch.Radar.Domain.Tokens;
using TideWatch.Radar.Infrastructure;

namespace TideWatch.Radar.Tests;

/// <summary>The whole service without web host, messaging or timer.</summary>
public sealed class RadarHarness : IRadarClient, IAsyncDisposable
{
    private readonly ServiceProvider _services;

    public RadarHarness()
    {
        var database = Guid.NewGuid().ToString();
        var configuration = new ConfigurationBuilder().Build();
        _services = new ServiceCollection()
            .AddLogging()
            .AddDbContext<RadarDbContext>(o => o.UseInMemoryDatabase(database))
            .AddRadarRules(configuration)
            .AddRadarCommands(configuration)
            .AddRadarQueries()
            .AddSingleton<TimeProvider>(Clock)
            .AddSingleton<IRadarClient>(this)
            .BuildServiceProvider(validateScopes: true);
    }

    public FakeClock Clock { get; } = new();
    public List<RadarView> Updates { get; } = [];
    public List<SignalView> Raised { get; } = [];

    public Task ApplyAsync(params ITokenChange[] changes) =>
        UseAsync<ApplyTokenChangesHandler>(h => h.ExecuteAsync(new ApplyTokenChanges(changes), default));

    public Task RunCycleAsync() => UseAsync<RadarCycle>(c => c.RunAsync(default));

    /// <summary>Moves the clock, stores the changes made at that time and lets the radar take one turn.</summary>
    public async Task TurnAsync(TimeSpan later, Func<ITokenChange[]>? changes = null)
    {
        Clock.Now += later;
        await ApplyAsync(changes?.Invoke() ?? []);
        await RunCycleAsync();
    }

    public Task<RadarView> RadarAsync(DateTimeOffset? at = null) => QueryAsync<RadarQuery, RadarView>(q => q.GetAsync(at, default));

    public Task<ThemeDetail?> ThemeAsync(string slug, DateTimeOffset? at = null, int hours = 24) =>
        QueryAsync<ThemeDetailQuery, ThemeDetail?>(q => q.GetAsync(slug, at, hours, default));

    public Task<ReportCard> ReportCardAsync() => QueryAsync<ReportCardQuery, ReportCard>(q => q.GetAsync(default));

    public async Task<TResult> QueryAsync<TService, TResult>(Func<TService, Task<TResult>> query)
        where TService : notnull
    {
        await using var scope = _services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task radarUpdated(RadarView radar)
    {
        Updates.Add(radar);
        return Task.CompletedTask;
    }

    public Task signalRaised(SignalView signal)
    {
        Raised.Add(signal);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    private async Task UseAsync<TService>(Func<TService, Task> use) where TService : notnull
    {
        await using var scope = _services.CreateAsyncScope();
        await use(scope.ServiceProvider.GetRequiredService<TService>());
    }
}

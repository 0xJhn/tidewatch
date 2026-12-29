using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TideWatch.ServiceDefaults.Persistence;
using TideWatch.Themes.Application;
using TideWatch.Themes.Application.Copilot;
using TideWatch.Themes.Contracts;
using TideWatch.Themes.Domain;
using TideWatch.Themes.Infrastructure;
using TideWatch.Themes.Infrastructure.Copilot;

namespace TideWatch.Themes.Tests;

/// <summary>The use cases on an in-memory database, without a web host or messaging.</summary>
public sealed class TestService : IDisposable
{
    private readonly ServiceProvider _services;

    public TestService(int dailyPromptLimit = 20)
    {
        var database = Guid.NewGuid().ToString();
        _services = new ServiceCollection()
            .AddDbContext<ThemesDbContext>(o => o.UseInMemoryDatabase(database))
            .AddScoped<IEventOutbox<ThemesDbContext>, FakeOutbox>()
            .AddSingleton(Sent)
            .AddSingleton<TimeProvider>(Clock)
            .AddSingleton<IThemeClassifier, SourceHintClassifier>()
            .AddSingleton<IThemeClassifier, KeywordClassifier>()
            .AddSingleton<ThemeSorter>()
            .AddScoped<TokenObserver>()
            .AddScoped<ThemeEditor>()
            .AddScoped<ManualAssigner>()
            .AddScoped<ThemeSuggester>()
            .AddScoped<SuggestionAccepter>()
            .AddScoped<CopilotBatches>()
            .AddScoped<IThemeRepository, ThemeRepository>()
            .AddScoped<ITokenRepository, TokenRepository>()
            .AddScoped<ICopilotUsageRepository, CopilotUsageRepository>()
            .AddScoped<IChangePublisher, ChangePublisher>()
            .AddSingleton<IOptions<CopilotOptions>>(
                Options.Create(new CopilotOptions { Enabled = true, DailyPromptLimit = dailyPromptLimit }))
            .BuildServiceProvider();

        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<ThemesDbContext>().Database.EnsureCreated();
        Retry = new ConflictRetry(_services.GetRequiredService<IServiceScopeFactory>());
        Job = new CopilotSortingJob(
            Copilot, new CopilotThemeClassifier(Copilot), Retry, Health, Clock, NullLogger<CopilotSortingJob>.Instance);
    }

    public FakeClock Clock { get; } = new();
    public SentEvents Sent { get; } = [];
    public FakeCopilotChat Copilot { get; } = new();
    public CopilotHealth Health { get; } = new();
    public ConflictRetry Retry { get; }
    public CopilotSortingJob Job { get; }

    public Task Do<TUseCase>(Func<TUseCase, Task> work) where TUseCase : notnull => Retry.RunAsync(work);

    public Task<TResult> Get<TUseCase, TResult>(Func<TUseCase, Task<TResult>> work) where TUseCase : notnull =>
        Retry.RunAsync(work);

    public Task Observe(
        string address, string name, string? hint = null, string? description = null, DateTimeOffset? at = null) =>
        Do<TokenObserver>(o => o.ObserveAsync(
            new TokenObserved(address, name, "", description, hint, at ?? Clock.GetUtcNow()), CancellationToken.None));

    public Task Assign(string address, string slug) =>
        Do<ManualAssigner>(a => a.AssignAsync(address, slug, CancellationToken.None));

    public Task<TokenAssignment> Token(string address) =>
        Get<ThemesDbContext, TokenAssignment>(db => db.Tokens.SingleAsync(t => t.TokenAddress == address));

    public void Dispose() => _services.Dispose();
}

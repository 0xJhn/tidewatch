using TideWatch.ServiceDefaults;
using TideWatch.ServiceDefaults.Messaging;
using TideWatch.ServiceDefaults.Persistence;
using TideWatch.Themes.Application;
using TideWatch.Themes.Application.Copilot;
using TideWatch.Themes.Contracts;
using TideWatch.Themes.Controllers;
using TideWatch.Themes.Domain;
using TideWatch.Themes.Infrastructure;
using TideWatch.Themes.Infrastructure.Copilot;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddTideWatchDatabase<ThemesDbContext>("themes");
builder.AddTideWatchMessaging("themes", typeof(Program).Assembly, topology => topology
    .Handles<TokenObserved>()
    .Publishes<ThemeAssigned>());

builder.Services.AddControllers();
builder.Services.AddExceptionHandler<ErrorResponses>();
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);

// Tried in this order.
builder.Services.AddSingleton<IThemeClassifier, SourceHintClassifier>();
builder.Services.AddSingleton<IThemeClassifier, KeywordClassifier>();

builder.Services.AddSingleton<ThemeSorter>();
builder.Services.AddScoped<TokenObserver>();
builder.Services.AddScoped<ThemeEditor>();
builder.Services.AddScoped<ManualAssigner>();
builder.Services.AddScoped<ThemeSuggester>();
builder.Services.AddScoped<SuggestionAccepter>();

builder.Services.AddScoped<IThemeRepository, ThemeRepository>();
builder.Services.AddScoped<ITokenRepository, TokenRepository>();
builder.Services.AddScoped<ICopilotUsageRepository, CopilotUsageRepository>();
builder.Services.AddScoped<IChangePublisher, ChangePublisher>();
builder.Services.AddScoped<ThemeQueries>();
builder.Services.AddSingleton<ConflictRetry>();

var copilot = builder.Configuration.GetSection(CopilotOptions.Section);
builder.Services.AddOptions<CopilotOptions>().Bind(copilot).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddSingleton<CopilotHealth>();
if (copilot.GetValue<bool>(nameof(CopilotOptions.Enabled)))
{
    builder.Services.AddSingleton<ICopilotChat, CopilotSdkChat>();
    builder.Services.AddSingleton<CopilotThemeClassifier>();
    builder.Services.AddScoped<CopilotBatches>();
    builder.Services.AddHostedService<CopilotSortingJob>();
}

var app = builder.Build();

await app.InitializeDatabaseAsync<ThemesDbContext>();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapDefaultEndpoints();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.RunAsync();

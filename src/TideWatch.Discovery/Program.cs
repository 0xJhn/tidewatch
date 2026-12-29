using Microsoft.Extensions.DependencyInjection.Extensions;
using TideWatch.Discovery.Application;
using TideWatch.Discovery.Contracts;
using TideWatch.Discovery.Infrastructure;
using TideWatch.Discovery.Infrastructure.DexScreener;
using TideWatch.Discovery.Infrastructure.GeckoTerminal;
using TideWatch.ServiceDefaults;
using TideWatch.ServiceDefaults.Http;
using TideWatch.ServiceDefaults.Jobs;
using TideWatch.ServiceDefaults.Messaging;
using TideWatch.ServiceDefaults.Persistence;
using Wolverine;

var builder = WebApplication.CreateBuilder(args);
var options = builder.Configuration.GetSection(DiscoveryOptions.Section).Get<DiscoveryOptions>()
              ?? new DiscoveryOptions();

builder.AddServiceDefaults();
builder.AddTideWatchDatabase<DiscoveryDbContext>("discovery");
builder.AddTideWatchMessaging("discovery", typeof(Program).Assembly, topology => topology
    .Handles<CoinsSpotted>()
    .Publishes<TokenObserved>()
    .Publishes<MarketSnapshotsTaken>());

builder.Services.AddSingleton(options);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RunLog>();
builder.Services.AddSingleton<CatalogLock>();
builder.Services.AddScoped<ITokenStore, TokenStore>();
builder.Services.AddScoped<ITokenQueries, TokenQueries>();
builder.Services.AddScoped<MarketReader>();
builder.Services.AddScoped<DiscoverTokens>();
// Wolverine refuses to build handlers whose dependencies it cannot construct itself, such as a DbContext.
builder.Services.ConfigureWolverine(o => o.CodeGeneration.AlwaysUseServiceLocationFor<DiscoverTokens>());
builder.Services.AddScoped<RefreshMarkets>();

// DEX Screener allows 60 list calls and 300 token calls a minute. Stay well under both.
var dexScreener = new Uri(builder.Configuration["DexScreener:BaseUrl"] ?? "https://api.dexscreener.com");
builder.Services.AddRateLimitedClient<DexScreenerListsClient, DexScreenerListsClient>(dexScreener, 45);
builder.Services.AddRateLimitedClient<IMarketData, DexScreenerMarketData>(dexScreener, 200);

// Relative paths only append to a base address that ends in a slash.
var geckoTerminal = builder.Configuration["GeckoTerminal:BaseUrl"] ?? "https://api.geckoterminal.com/api/v2";
builder.Services.AddRateLimitedClient<BusiestTokensSource, BusiestTokensSource>(
    new Uri(geckoTerminal.TrimEnd('/') + "/"), BusiestTokensSource.CallsPerMinute);

if (options.RunJobs)
{
    AddSource<LatestProfilesSource>(options.ProfilesInterval);
    AddSource<TrendingMetasSource>(options.MetasInterval);
    AddSource<BusiestTokensSource>(options.BusiestInterval);
    builder.Services.AddRepeatingJob("Market refresh", options.RefreshInterval,
        (services, stopping) => services.GetRequiredService<RefreshMarkets>().RunAsync(stopping));
}

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();
await app.InitializeDatabaseAsync<DiscoveryDbContext>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.MapDefaultEndpoints();
await app.RunAsync();

void AddSource<TSource>(TimeSpan interval) where TSource : class, ITokenSource
{
    // A source with its own web client is registered already.
    builder.Services.TryAddScoped<TSource>();
    builder.Services.AddRepeatingJob(typeof(TSource).Name, interval, (services, stopping) =>
        services.GetRequiredService<DiscoverTokens>().RunAsync(services.GetRequiredService<TSource>(), stopping));
}

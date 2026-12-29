using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TideWatch.Flow.Application;
using TideWatch.Flow.Application.Feeds;
using TideWatch.Flow.Application.Queries;
using TideWatch.Flow.Domain.Calls;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Coins.Checks;
using TideWatch.Flow.Domain.Narratives;
using TideWatch.Flow.Domain.Traders;
using TideWatch.Flow.Domain.Trades;
using TideWatch.Flow.Infrastructure;
using TideWatch.Flow.Infrastructure.Gmgn;
using TideWatch.Flow.Infrastructure.Storage;
using TideWatch.ServiceDefaults.Jobs;
using TideWatch.ServiceDefaults.Persistence;
using Wolverine;

namespace TideWatch.Flow;

public static class FlowServiceExtensions
{
    /// <summary>The questions TideWatch asks. A new check or situation is one class and one line here.</summary>
    public static IServiceCollection AddFlowRules(this IServiceCollection services)
    {
        // In this order: warnings go before good news.
        services.AddSingleton<IFlowRule, ExitRule>();
        services.AddSingleton<IFlowRule, SplitRule>();
        services.AddSingleton<IFlowRule, HypeRule>();
        services.AddSingleton<IFlowRule, ClusterRule>();
        services.AddSingleton<FlowReader>();

        services.AddSingleton<ICoinCheck, WashTradingCheck>();
        services.AddSingleton<ICoinCheck, LiquidityCheck>();
        services.AddSingleton<ICoinCheck, AuthorityCheck>();
        services.AddSingleton<ICoinCheck, CreatorHoldingCheck>();
        services.AddSingleton<ICoinCheck, CreatorRecordCheck>();
        services.AddSingleton<ICoinCheck, CopycatCheck>();
        foreach (var check in ShareCheck.Defaults)
        {
            services.AddSingleton(check);
        }

        services.AddSingleton<CoinInspector>();

        services.AddSingleton<ITraderCheck, RecordCheck>();
        services.AddSingleton<ITraderCheck, EdgeCheck>();
        services.AddSingleton<ITraderCheck, PaceCheck>();
        services.AddSingleton<ITraderCheck, LossCheck>();
        services.AddSingleton<TraderInspector>();
        return services;
    }

    public static IHostApplicationBuilder AddFlowStorage(this IHostApplicationBuilder builder)
    {
        builder.AddTideWatchDatabase<FlowDbContext>("flow");
        var services = builder.Services;
        services.AddScoped<ITapeStore, TapeStore>();
        services.AddScoped<ITraderStore, TraderStore>();
        services.AddScoped<IAlertStore, AlertStore>();
        services.AddScoped<IThemeStore, ThemeStore>();
        // Wolverine refuses to build handlers whose dependencies it cannot construct itself, such as a DbContext.
        services.ConfigureWolverine(o => o.CodeGeneration.AlwaysUseServiceLocationFor<IThemeStore>());

        services.AddSingleton<LiveBoards>();
        services.AddSingleton<FeedLog>();
        services.AddSingleton(new RecentItems<Launch>(l => l.Address, l => l.CreatedAt, 5_000));
        services.AddSingleton(new RecentItems<MarketSignal>(s => s.Id, s => s.At, 500));
        services.AddSingleton(new RecentItems<CoinCall>(c => c.Id, c => c.At, 1_000));
        return builder;
    }

    public static IServiceCollection AddFlowQueries(this IServiceCollection services)
    {
        services.AddScoped<CoinCards>();
        services.AddScoped<CoinBoardQueries>();
        services.AddScoped<CoinDossierQueries>();
        services.AddScoped<ChartQueries>();
        services.AddScoped<TapeQueries>();
        services.AddScoped<AlertQueries>();
        services.AddScoped<NarrativeQueries>();
        services.AddScoped<TraderQueries>();
        services.AddScoped<ChatterQueries>();
        services.AddScoped<BriefQueries>();
        return services;
    }

    public static IHostApplicationBuilder AddGmgn(this IHostApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddSettings<GmgnOptions>(GmgnOptions.Section);
        services.AddSingleton<GmgnBudget>();
        services.AddSingleton<GmgnCosts>();
        services.AddSingleton<GmgnPause>();
        services.AddSingleton<GmgnHealth>();
        services.AddSingleton<ISourceHealth, GmgnSourceHealth>();
        services.AddHttpClient<IGmgnConnection, GmgnConnection>((provider, http) =>
        {
            http.BaseAddress = new Uri(provider.GetRequiredService<GmgnOptions>().BaseUrl);
            http.Timeout = TimeSpan.FromSeconds(20);
            http.DefaultRequestHeaders.UserAgent.ParseAdd("dotnet-client/1.0");
        }).ConfigurePrimaryHttpMessageHandler(GmgnConnection.CreateHandler);

        services.AddMemoryCache();
        services.AddScoped<ITradeSource, GmgnTape>();
        services.AddScoped<IBoardSource, GmgnBoards>();
        services.AddScoped<ISignalSource, GmgnSignals>();
        services.AddScoped<ICallSource, GmgnCallouts>();
        services.AddScoped<ITraderStatsSource, GmgnTraderStats>();
        services.AddScoped<GmgnCoins>();
        services.AddScoped(provider =>
        {
            var gmgn = provider.GetRequiredService<GmgnCoins>();
            return new CachedCoins(gmgn, gmgn, provider.GetRequiredService<IMemoryCache>());
        });
        services.AddScoped<ICoinSource>(provider => provider.GetRequiredService<CachedCoins>());
        services.AddScoped<ICandleSource>(provider => provider.GetRequiredService<CachedCoins>());
        return builder;
    }

    /// <summary>Together these spend about 1 of the 5 units a second that the Free plan allows.</summary>
    public static IHostApplicationBuilder AddFeeds(this IHostApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection(FlowOptions.Section).Get<FlowOptions>() ?? new FlowOptions();
        var services = builder.Services;
        services.AddSingleton(options);
        services.AddSingleton(Random.Shared);
        services.AddSingleton<FeedRunner>();
        services.AddScoped<ISpotlight, EventSpotlight>();
        if (!options.RunJobs)
        {
            return builder;
        }

        Add<TapeFeed>("Smart money and KOL trades", 15);
        Add<FastTrendingFeed>("Trending (5m, 1h)", 30);
        Add<SlowTrendingFeed>("Trending (6h, 24h)", 120);
        Add<LaunchFeed>("Launches", 30);
        Add<SearchedFeed>("Most searched", 60);
        Add<SignalFeed>("Signals", 60);
        Add<CallFeed>("Calls", 30);
        Add<TraderStatsFeed>("Trader figures", 10);
        Add<AlertFeed>("Alerts", 15);
        Add<GradeFeed>("Alert grading", 60);
        Add<SpotlightFeed>("Coins for the radar", 120);
        Add<TapeCleanup>("Clean-up", 3600);
        return builder;

        void Add<TFeed>(string name, int seconds) where TFeed : class, IFeed
        {
            services.AddScoped<TFeed>();
            services.AddRepeatingJob(name, TimeSpan.FromSeconds(seconds) * options.IntervalScale, (provider, stopping) =>
                provider.GetRequiredService<FeedRunner>().RunAsync(name, provider.GetRequiredService<TFeed>(), stopping));
        }
    }

    private static void AddSettings<T>(this IServiceCollection services, string section) where T : class
    {
        services.AddOptions<T>().BindConfiguration(section);
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<T>>().Value);
    }
}

using Microsoft.Extensions.Options;
using TideWatch.ServiceDefaults.Http;
using TideWatch.ServiceDefaults.Persistence;
using TideWatch.Trust.Application;
using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Domain;
using TideWatch.Trust.Domain.Flags;
using TideWatch.Trust.Infrastructure;
using TideWatch.Trust.Infrastructure.Sources;
using Wolverine;

namespace TideWatch.Trust;

public static class TrustServiceExtensions
{
    public static IHostApplicationBuilder AddTrustScoring(this IHostApplicationBuilder builder)
    {
        builder.AddTideWatchDatabase<TrustDbContext>("trust");

        var services = builder.Services;
        services.AddSettings<FlagThresholds>("Trust:Thresholds");
        services.AddSettings<RescoreRules>("Trust:Rescore");
        services.AddSingleton(TimeProvider.System);

        services.AddSingleton<IVolumeFlag, RepeatTradersFlag>();
        services.AddSingleton<IVolumeFlag, ThinLiquidityFlag>();
        services.AddSingleton<IVolumeFlag, EmptyPoolFlag>();
        services.AddSingleton<IVolumeFlag, FlatPriceFlag>();
        services.AddSingleton<IVolumeFlag, BalancedTradesFlag>();
        services.AddSingleton<IVolumeFlag, LinkedInsidersFlag>();
        services.AddSingleton<IVolumeFlag, WashTradingFlag>();
        services.AddSingleton<SuspicionPolicy>();
        services.AddSingleton<TrustAssessor>();

        services.AddScoped<ITrustStore, TrustStore>();
        services.AddScoped<TrustScoring>();
        // Wolverine refuses to build handlers whose dependencies it cannot construct itself, such as a DbContext.
        services.ConfigureWolverine(o => o.CodeGeneration.AlwaysUseServiceLocationFor<TrustScoring>());
        services.AddScoped<ITrustQueries, TrustQueries>();
        return builder;
    }

    public static IHostApplicationBuilder AddDeepChecks(this IHostApplicationBuilder builder)
    {
        var services = builder.Services;
        services.AddSettings<DeepCheckOptions>("Trust");
        services.AddSingleton<DeepCheckStatus>();
        services.AddSingleton<DeepCheckSelection>();
        services.AddSingleton<IEvidenceSink, ScopedEvidenceSink>();
        services.AddScoped<IDeepCheckCandidates, DeepCheckCandidates>();
        services.AddScoped<SourceRunner>();
        services.AddScoped<DeepCheckCycle>();

        builder.AddEvidenceSource<GeckoTerminalSource>(
            "GeckoTerminal", "https://api.geckoterminal.com/api/v2", GeckoTerminalSource.CallsPerMinute);
        builder.AddEvidenceSource<RugCheckSource>(
            "RugCheck", "https://api.rugcheck.xyz", RugCheckSource.CallsPerMinute);

        if (builder.Configuration.GetValue("Trust:DeepChecksEnabled", true))
        {
            services.AddHostedService<DeepCheckJob>();
        }

        return builder;
    }

    private static void AddEvidenceSource<TSource>(
        this IHostApplicationBuilder builder, string section, string defaultUrl, int callsPerMinute)
        where TSource : class, IEvidenceSource
    {
        // Relative paths only append to a base address that ends in a slash.
        var url = builder.Configuration.GetValue($"{section}:BaseUrl", defaultUrl)!.TrimEnd('/') + "/";
        builder.Services.AddRateLimitedClient<TSource, TSource>(new Uri(url), callsPerMinute);
        builder.Services.AddTransient<IEvidenceSource>(sp => sp.GetRequiredService<TSource>());
    }

    private static void AddSettings<T>(this IServiceCollection services, string section) where T : class
    {
        services.AddOptions<T>().BindConfiguration(section);
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<T>>().Value);
    }
}

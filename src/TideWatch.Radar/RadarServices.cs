using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using TideWatch.Radar.Application;
using TideWatch.Radar.Application.Commands;
using TideWatch.Radar.Application.Queries;
using TideWatch.Radar.Domain.Stages;
using TideWatch.Radar.Domain.Themes;
using TideWatch.Radar.Infrastructure;
using Wolverine;

namespace TideWatch.Radar;

public static class RadarServices
{
    /// <summary>The rules. For stages and baselines the order matters: the first that applies wins.</summary>
    public static IServiceCollection AddRadarRules(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<StageThresholds>(configuration.GetSection(StageThresholds.Section));
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<StageThresholds>>().Value);

        services.AddSingleton<IStageRule, QuietRule>();
        services.AddSingleton<IStageRule, OneCoinRule>();
        services.AddSingleton<IStageRule, HeatingRule>();
        services.AddSingleton<IStageRule, EarlyRule>();
        services.AddSingleton<IStageRule, FadingRule>();
        services.AddSingleton<IStageRule, SteadyRule>();
        services.AddSingleton<StageClassifier>();

        services.AddSingleton<IBaselineStrategy, RecordedHistoryBaseline>();
        services.AddSingleton<IBaselineStrategy, TokenDayBaseline>();
        services.AddSingleton<ThemeCalculator>();
        return services;
    }

    public static IServiceCollection AddRadarCommands(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ITokenStore, TokenStore>();
        services.AddScoped<ISnapshotStore, SnapshotStore>();
        services.AddScoped<ISignalStore, SignalStore>();

        services.AddScoped<ApplyTokenChangesHandler>();
        // Wolverine writes code that builds a handler's dependencies, but EF Core's options only come from the container.
        services.ConfigureWolverine(o => o.CodeGeneration.AlwaysUseServiceLocationFor<ApplyTokenChangesHandler>());
        services.AddScoped<TakeSnapshotHandler>();
        services.AddScoped<GradeSignalsHandler>();
        services.AddScoped<PruneHistoryHandler>();

        services.Configure<RadarOptions>(configuration.GetSection(RadarOptions.Section));
        services.AddSingleton<ChangeFlag>();
        services.AddScoped<RadarCycle>();
        services.AddHostedService<RadarTimer>();
        return services;
    }

    public static IServiceCollection AddRadarQueries(this IServiceCollection services)
    {
        services.AddScoped<IRadarRecords, RadarRecords>();
        services.AddScoped<RadarQuery>();
        services.AddScoped<SparklineQuery>();
        services.AddScoped<ThemeDetailQuery>();
        services.AddScoped<TimelineQuery>();
        services.AddScoped<VolumeHistoryQuery>();
        services.AddScoped<SignalsQuery>();
        services.AddScoped<ReportCardQuery>();
        return services;
    }

    public static IServiceCollection AddRadarHub(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton(sp => sp.GetRequiredService<IHubContext<RadarHub, IRadarClient>>().Clients.All);
        return services;
    }
}

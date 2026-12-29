using TideWatch.Radar;
using TideWatch.Radar.Contracts;
using TideWatch.Radar.Infrastructure;
using TideWatch.ServiceDefaults;
using TideWatch.ServiceDefaults.Messaging;
using TideWatch.ServiceDefaults.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddTideWatchDatabase<RadarDbContext>("radar");
builder.AddTideWatchMessaging("radar", typeof(RadarDbContext).Assembly, events => events
    .Handles<TokenObserved>()
    .Handles<MarketSnapshotsTaken>()
    .Handles<ThemeAssigned>()
    .Handles<TrustScored>());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddRadarRules(builder.Configuration);
builder.Services.AddRadarCommands(builder.Configuration);
builder.Services.AddRadarQueries();
builder.Services.AddRadarHub();
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.MapHub<RadarHub>("/hubs/radar");
app.MapDefaultEndpoints();

await app.InitializeDatabaseAsync<RadarDbContext>();
await app.RunAsync();

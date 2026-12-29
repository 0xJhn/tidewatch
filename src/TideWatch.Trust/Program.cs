using System.Text.Json.Serialization;
using TideWatch.ServiceDefaults;
using TideWatch.ServiceDefaults.Messaging;
using TideWatch.ServiceDefaults.Persistence;
using TideWatch.Trust;
using TideWatch.Trust.Contracts;
using TideWatch.Trust.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddTrustScoring();
builder.AddDeepChecks();
builder.AddTideWatchMessaging("trust", typeof(Program).Assembly, events => events
    .Handles<MarketSnapshotsTaken>()
    .Handles<CoinsSpotted>()
    .Publishes<TrustScored>());

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapDefaultEndpoints();
app.MapControllers();

await app.InitializeDatabaseAsync<TrustDbContext>();
await app.RunAsync();

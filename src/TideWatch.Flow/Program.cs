using System.Text.Json.Serialization;
using TideWatch.Flow;
using TideWatch.Flow.Contracts;
using TideWatch.Flow.Infrastructure;
using TideWatch.Flow.Infrastructure.Storage;
using TideWatch.ServiceDefaults;
using TideWatch.ServiceDefaults.Messaging;
using TideWatch.ServiceDefaults.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddFlowRules();
builder.AddFlowStorage();
builder.Services.AddFlowQueries();
builder.AddGmgn();
builder.AddFeeds();
builder.AddTideWatchMessaging("flow", typeof(Program).Assembly, events => events
    .Handles<ThemeAssigned>()
    .Publishes<CoinsSpotted>());

builder.Services.AddExceptionHandler<GmgnProblemHandler>();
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

await app.InitializeDatabaseAsync<FlowDbContext>();
await app.RunAsync();

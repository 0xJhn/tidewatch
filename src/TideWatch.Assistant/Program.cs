using TideWatch.Assistant;
using TideWatch.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient<ITideWatchApi, GatewayApi>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["GatewayUrl"]!);
    http.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services
    .AddMcpServer(o => o.ServerInstructions = Instructions.Text)
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<RadarTools>()
    .WithTools<TokenTools>()
    .WithTools<FlowTools>()
    .WithTools<CoinTools>()
    .WithTools<TraderTools>()
    .WithPrompts<Prompts>();

var app = builder.Build();
app.MapDefaultEndpoints();
app.MapMcp("/mcp");
app.Run();

public partial class Program;

using Aspire.Hosting.Dotnet;

// Starts all of TideWatch with one command. Set UseContainers=true once Podman or Docker
// runs, to switch from in-memory data and sockets to PostgreSQL and RabbitMQ.
var builder = DistributedApplication.CreateBuilder(args);
var useContainers = builder.Configuration["UseContainers"] == "true";
var postgres = useContainers ? builder.AddPostgres("postgres").WithDataVolume() : null;
var rabbit = useContainers ? builder.AddRabbitMQ("rabbitmq") : null;

var radar = AddDataService("radar", 5104);
var trust = AddDataService("trust", 5103);
var themes = AddDataService("themes", 5102);
var discovery = AddDataService("discovery", 5101).WaitFor(radar).WaitFor(trust).WaitFor(themes);

var flow = AddDataService("flow", 5106).WaitFor(discovery);

var gateway = AddService("gateway", 5100).WaitFor(discovery).WaitFor(flow);
AddService("assistant", 5105).WaitFor(gateway);
builder.AddJavaScriptApp("web", "../../web", "start")
    .WithHttpEndpoint(port: 4200, isProxied: false)
    .WaitFor(gateway);

builder.Build().Run();

IResourceBuilder<DotnetProjectResource> AddService(string name, int port)
{
    var project = $"TideWatch.{char.ToUpperInvariant(name[0])}{name[1..]}";
    return builder.AddDotnetProject(name, $"../{project}/{project}.csproj")
        .WithHttpEndpoint(port: port, isProxied: false)
        .WithHttpHealthCheck("/health");
}

IResourceBuilder<DotnetProjectResource> AddDataService(string name, int port)
{
    var service = AddService(name, port);
    if (postgres is null || rabbit is null)
    {
        return service;
    }

    // Each service gets its own database: no service can reach another's tables.
    var database = postgres.AddDatabase($"{name}-db");
    return service
        .WithEnvironment("Database__Provider", "Postgres")
        .WithEnvironment("ConnectionStrings__database", database)
        .WithEnvironment("Messaging__Transport", "RabbitMq")
        .WithEnvironment("ConnectionStrings__rabbitmq", rabbit)
        .WaitFor(database)
        .WaitFor(rabbit);
}

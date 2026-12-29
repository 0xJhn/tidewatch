using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Net.Sockets;
using TideWatch.ServiceDefaults.Messaging;
using TideWatch.ServiceDefaults.Persistence;
using Wolverine.Attributes;

namespace TideWatch.ServiceDefaults.Tests;

public class MessagingTests
{
    [Fact]
    public async Task An_event_reaches_another_service_that_has_its_own_copy_of_the_contract()
    {
        var port = FreePort();
        using var receiver = Build("receiver", new() { ["Messaging:ListenPort"] = $"{port}" }, t => t.Handles<Received.Ping>());
        using var sender = Build("sender", new() { ["Messaging:Subscribers:tidewatch.test-ping:0"] = $"{port}" }, t => t.Publishes<Sent.Ping>());
        await receiver.StartAsync();
        await sender.StartAsync();

        await using (var scope = sender.Services.CreateAsyncScope())
        {
            var outbox = scope.ServiceProvider.GetRequiredService<IEventOutbox<TestDb>>();
            await outbox.SaveAndPublishAsync([new Sent.Ping("hello", 1.5m)], CancellationToken.None);
        }

        var ping = await Received.PingHandler.Result.Task.WaitAsync(TimeSpan.FromSeconds(20));

        // Disposing a running host waits 30 seconds for Wolverine to drain. Stopping it first does not.
        await sender.StopAsync();
        await receiver.StopAsync();
        Assert.Equal(new Received.Ping("hello", 1.5m), ping);
    }

    private static IHost Build(string name, Dictionary<string, string?> settings, Action<MessagingTopology> topology)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration.AddInMemoryCollection(settings);
        builder.AddTideWatchDatabase<TestDb>(name);
        builder.AddTideWatchMessaging(name, typeof(MessagingTests).Assembly, topology);
        return builder.Build();
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}

public class TestDb(DbContextOptions<TestDb> options) : DbContext(options);

public static class Sent
{
    [MessageIdentity("tidewatch.test-ping")]
    public record Ping(string Text, decimal Amount);
}

public static class Received
{
    [MessageIdentity("tidewatch.test-ping")]
    public record Ping(string Text, decimal Amount);

    public static class PingHandler
    {
        public static TaskCompletionSource<Ping> Result { get; } = new();
        public static void Handle(Ping ping) => Result.TrySetResult(ping);
    }
}

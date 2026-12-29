using System.Reflection;
using JasperFx.CodeGeneration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using TideWatch.ServiceDefaults.Persistence;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;
using Wolverine.RabbitMQ;
using Wolverine.Transports.Tcp;

namespace TideWatch.ServiceDefaults.Messaging;

/// <summary>Declares which integration events a service sends and receives.</summary>
public sealed class MessagingTopology
{
    internal List<Type> Published { get; } = [];
    internal List<Type> Handled { get; } = [];

    public MessagingTopology Publishes<T>()
    {
        Published.Add(typeof(T));
        return this;
    }

    public MessagingTopology Handles<T>()
    {
        Handled.Add(typeof(T));
        return this;
    }
}

public static class MessagingExtensions
{
    /// <summary>
    /// Wires up integration events. Every event type must carry [MessageIdentity("tidewatch.some-event")]:
    /// services keep their own copy of each contract and match on that name, not on the .NET type.
    /// </summary>
    public static IHostApplicationBuilder AddTideWatchMessaging(
        this IHostApplicationBuilder builder,
        string serviceName,
        Assembly handlers,
        Action<MessagingTopology> configure)
    {
        var topology = new MessagingTopology();
        configure(topology);

        var messaging = builder.Configuration.GetSection(MessagingOptions.Section).Get<MessagingOptions>()
                        ?? new MessagingOptions();
        var database = DatabaseOptions.From(builder.Configuration);

        builder.UseWolverine(opts =>
        {
            opts.ServiceName = serviceName;
            opts.ApplicationAssembly = handlers;
            // Production would otherwise expect handler code generated ahead of time.
            opts.CodeGeneration.TypeLoadMode = TypeLoadMode.Dynamic;

            if (database.Provider == DatabaseProvider.Postgres)
            {
                opts.PersistMessagesWithPostgresql(database.RequireConnectionString(), "wolverine");
                opts.UseEntityFrameworkCoreTransactions();
                opts.Policies.UseDurableOutboxOnAllSendingEndpoints();
                opts.Policies.UseDurableInboxOnAllListeners();
            }

            if (messaging.Transport == MessageTransport.RabbitMq)
            {
                ConfigureRabbitMq(opts, builder.Configuration, serviceName, topology);
            }
            else
            {
                ConfigureTcp(opts, messaging, topology);
            }
        });

        return builder;
    }

    public static string EventName(Type type) =>
        type.GetCustomAttribute<MessageIdentityAttribute>()?.Alias
        ?? throw new InvalidOperationException($"{type.Name} needs a [MessageIdentity] attribute.");

    private static void ConfigureTcp(WolverineOptions opts, MessagingOptions messaging, MessagingTopology topology)
    {
        if (topology.Handled.Count > 0 && messaging.ListenPort is { } port)
        {
            opts.ListenAtPort(port);
        }

        foreach (var type in topology.Published)
        {
            foreach (var subscriber in messaging.Subscribers.GetValueOrDefault(EventName(type), []))
            {
                opts.Publish(rule => rule.Message(type).ToPort(subscriber));
            }
        }
    }

    private static void ConfigureRabbitMq(
        WolverineOptions opts, IConfiguration configuration, string serviceName, MessagingTopology topology)
    {
        var connection = configuration.GetConnectionString("rabbitmq")
                         ?? throw new InvalidOperationException("ConnectionStrings:rabbitmq is required for RabbitMq.");
        var rabbit = opts.UseRabbitMq(new Uri(connection)).AutoProvision();

        foreach (var type in topology.Published)
        {
            opts.Publish(rule => rule.Message(type).ToRabbitExchange(EventName(type)));
        }

        foreach (var name in topology.Handled.Select(EventName))
        {
            var queue = $"{serviceName}.{name}";
            rabbit.BindExchange(name, ExchangeType.Fanout).ToQueue(queue);
            opts.ListenToRabbitQueue(queue);
        }
    }
}

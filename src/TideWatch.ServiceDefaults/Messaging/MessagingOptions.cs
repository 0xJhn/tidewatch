namespace TideWatch.ServiceDefaults.Messaging;

public enum MessageTransport
{
    /// <summary>Direct sockets between local processes. Needs no broker, loses messages on a crash.</summary>
    Tcp,
    RabbitMq,
}

public sealed class MessagingOptions
{
    public const string Section = "Messaging";

    public MessageTransport Transport { get; init; } = MessageTransport.Tcp;

    /// <summary>TCP only: the port this service receives events on.</summary>
    public int? ListenPort { get; init; }

    /// <summary>TCP only: event name to the ports of the services that want it.</summary>
    public Dictionary<string, int[]> Subscribers { get; init; } = [];
}

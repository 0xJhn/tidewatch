namespace TideWatch.Flow.Domain.Trades;

public enum FlowState
{
    /// <summary>Several watched wallets, smart money among them, are buying the same coin.</summary>
    Cluster,
    /// <summary>Only wallets with a following are buying. They earn from attention, too.</summary>
    Hype,
    /// <summary>Smart money sells while wallets with a following buy.</summary>
    Split,
    /// <summary>The watched wallets are leaving.</summary>
    Exit,
    Mixed,
}

public sealed record FlowReading(CoinFlow Flow, FlowState State, string Reason);

/// <summary>One recognisable situation. Returns the reason when it applies.</summary>
public interface IFlowRule
{
    FlowState State { get; }

    string? Explain(CoinFlow flow);
}

/// <summary>Asks the rules in order. The first that applies names the situation, so warnings go before good news.</summary>
public sealed class FlowReader(IEnumerable<IFlowRule> rules)
{
    public FlowReading Read(CoinFlow flow)
    {
        foreach (var rule in rules)
        {
            if (rule.Explain(flow) is { } reason)
            {
                return new(flow, rule.State, reason);
            }
        }

        return new(flow, FlowState.Mixed, $"{flow.Buyers} buying, {flow.Sellers} selling");
    }
}

public sealed class ExitRule : IFlowRule
{
    public FlowState State => FlowState.Exit;

    public string? Explain(CoinFlow flow) => flow.Sellers >= 3 && flow.Sellers >= 2 * flow.Buyers
        ? $"{flow.Sellers} watched wallets are selling, {(flow.Buyers == 0 ? "none" : flow.Buyers)} buying"
        : null;
}

public sealed class SplitRule : IFlowRule
{
    public FlowState State => FlowState.Split;

    public string? Explain(CoinFlow flow) => flow.SmartSellers >= 2 && flow.SmartSellers > flow.SmartBuyers && flow.KolBuyers >= 2
        ? $"{flow.SmartSellers} smart wallets are selling while {flow.KolBuyers} KOLs buy"
        : null;
}

public sealed class HypeRule : IFlowRule
{
    public FlowState State => FlowState.Hype;

    public string? Explain(CoinFlow flow) => flow.KolBuyers >= 3 && flow.SmartBuyers == 0
        ? $"{flow.KolBuyers} KOLs are buying, but no smart money"
        : null;
}

public sealed class ClusterRule : IFlowRule
{
    public FlowState State => FlowState.Cluster;

    public string? Explain(CoinFlow flow) => flow.Buyers >= 3 && flow.SmartBuyers >= 1 && flow.Buyers >= 2 * flow.Sellers
        ? $"{flow.SmartBuyers} smart {(flow.SmartBuyers == 1 ? "wallet" : "wallets")} and {flow.KolBuyers} {(flow.KolBuyers == 1 ? "KOL" : "KOLs")} are buying"
        : null;
}

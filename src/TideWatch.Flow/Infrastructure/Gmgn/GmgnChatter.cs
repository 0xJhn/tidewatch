using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Calls;
using TideWatch.ServiceDefaults.Solana;

namespace TideWatch.Flow.Infrastructure.Gmgn;

public sealed class GmgnSignals(IGmgnConnection gmgn) : ISignalSource
{
    private static readonly Dictionary<int, SignalType> Types = new()
    {
        [12] = SignalType.SmartMoneyBuy,
        [20] = SignalType.KolBuy,
        [6] = SignalType.PriceSpike,
        [7] = SignalType.AllTimeHigh,
        [11] = SignalType.CommunityTakeover,
        [18] = SignalType.CreatorClaim,
    };

    /// <summary>Coins this small spike all day long, so price signals below it are noise.</summary>
    private const int SmallestForPrice = 50_000;

    public async Task<IReadOnlyList<MarketSignal>> GetSignalsAsync(CancellationToken cancellationToken)
    {
        // Each group returns its own 50. In one shared group the price signals would push out all others.
        var body = new { chain = "sol", groups = Types.Select(t => GroupOf(t.Key, t.Value)) };
        var rows = await gmgn.SendAsync<IReadOnlyList<GmgnSignalRow>>(
            GmgnRequest.Post("/v1/market/token_signal", 4, body), cancellationToken);
        return [.. rows.Select(ToSignal).OfType<MarketSignal>()];
    }

    private static object GroupOf(int code, SignalType type) => type is SignalType.PriceSpike or SignalType.AllTimeHigh
        ? new { signal_type = new[] { code }, mc_min = SmallestForPrice }
        : new { signal_type = new[] { code } };

    private static MarketSignal? ToSignal(GmgnSignalRow row) =>
        row.Id is null || !Untrusted.IsSolanaAddress(row.TokenAddress) || GmgnValues.Time(row.TriggerAt) is not { } at
        || !Types.TryGetValue(GmgnValues.Count(row.SignalType), out var type)
            ? null
            : new(row.Id, at, type, row.TokenAddress!, row.Data?.Name ?? "Unnamed", row.Data?.Symbol ?? "?",
                GmgnValues.Link(row.Data?.Logo), row.TriggerMc, row.MarketCap, GmgnValues.Count(row.SignalTimes));
}

public sealed class GmgnCallouts(IGmgnConnection gmgn) : ICallSource
{
    public async Task<IReadOnlyList<CoinCall>> GetCallsAsync(CancellationToken cancellationToken)
    {
        var answer = await gmgn.SendAsync<GmgnCalls>(
            GmgnRequest.Post("/v1/callout/global", 3, new { chains = new[] { "sol" }, limit = 50, only_safe = true }), cancellationToken);
        return [.. (answer.List ?? []).Select(ToCall).OfType<CoinCall>()];
    }

    private static CoinCall? ToCall(GmgnCallRow row) =>
        row.Ulid is null || !Untrusted.IsSolanaAddress(row.CallWallet) || !Untrusted.IsSolanaAddress(row.CallToken)
        || GmgnValues.Time(row.CreateTime) is not { } at
            ? null
            : new(row.Ulid, at, row.CallWallet!, row.DisplayName ?? row.TwitterUsername ?? row.CallWallet![..6],
                GmgnValues.XHandle(row.TwitterUsername), GmgnValues.Link(row.WalletAvatar), GmgnValues.Count(row.CallerFollowerCount),
                row.IsKol == true, row.CallToken!, row.TokenSymbol ?? "?", GmgnValues.Link(row.TokenLogo), row.CallThesis?.SourceContent,
                row.CallMc, row.TokenMarketCap, row.Multiplier, row.PriceChange * 100, row.CurrentHoldingUsd,
                row is { SoldAmount: > 0, CurrentHoldingUsd: < 1 });
}

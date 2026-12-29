using TideWatch.Radar.Application.Commands;
using TideWatch.Radar.Contracts;
using TideWatch.Radar.Domain.Tokens;

namespace TideWatch.Radar.Application;

/// <summary>Where integration events come in. Translates them, decides nothing.</summary>
public sealed class TokenEventsHandler(ApplyTokenChangesHandler applyChanges)
{
    public Task HandleAsync(TokenObserved e, CancellationToken cancellationToken) => ApplyAsync(
        [new ProfileChange(e.TokenAddress, e.Name, e.Symbol, e.ImageUrl, e.Url, e.PairCreatedAt, e.ObservedAt)],
        cancellationToken);

    public Task HandleAsync(MarketSnapshotsTaken e, CancellationToken cancellationToken) => ApplyAsync(
        [.. e.Snapshots.Select(s => new MarketChange(
            s.TokenAddress, s.PriceUsd, s.LiquidityUsd, s.MarketCapUsd, s.VolumeH1, s.VolumeH24,
            s.PriceChangeH1, s.PriceChangeH24, s.PairCreatedAt, e.TakenAt))],
        cancellationToken);

    public Task HandleAsync(ThemeAssigned e, CancellationToken cancellationToken) => ApplyAsync(
        [new ThemeChange(e.TokenAddress, e.ThemeSlug, e.ThemeName, e.ThemeIcon, e.AssignedAt)],
        cancellationToken);

    public Task HandleAsync(TrustScored e, CancellationToken cancellationToken) => ApplyAsync(
        [new TrustChange(e.TokenAddress, e.Suspicion, e.TrustedShare, e.Flags, e.ScoredAt)],
        cancellationToken);

    private Task ApplyAsync(IReadOnlyCollection<ITokenChange> changes, CancellationToken cancellationToken) =>
        applyChanges.ExecuteAsync(new ApplyTokenChanges(changes), cancellationToken);
}

using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Contracts;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Application;

public static class CoinsSpottedHandler
{
    /// <summary>Coins that have no market data yet are skipped. The same news comes again within minutes.</summary>
    public static Task Handle(CoinsSpotted message, IEvidenceSink sink, CancellationToken cancellationToken) =>
        sink.RecordAsync(
            message.Coins.Where(c => c.IsWashTraded is not null).DistinctBy(c => c.TokenAddress).ToDictionary(
                c => c.TokenAddress,
                IDeepEvidence (c) => new WashReport(c.IsWashTraded!.Value, message.SpottedAt.ToUniversalTime())),
            cancellationToken);
}

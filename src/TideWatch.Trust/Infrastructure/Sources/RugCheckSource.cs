using System.Net;
using TideWatch.Trust.Application.DeepChecks;
using TideWatch.Trust.Domain;

namespace TideWatch.Trust.Infrastructure.Sources;

/// <summary>Finds wallets that are linked to each other, one token per call.</summary>
public sealed class RugCheckSource(HttpClient http, DeepCheckOptions options, TimeProvider clock) : IEvidenceSource
{
    /// <summary>The API reports a limit of 15 without saying per how long, so stay well below.</summary>
    public const int CallsPerMinute = 8;

    public string Name => "RugCheck";

    public IReadOnlyList<IReadOnlyList<DeepCheckCandidate>> PlanCalls(IReadOnlyList<DeepCheckCandidate> chosen)
    {
        var staleBefore = clock.GetUtcNow() - options.ReuseInsiderAnswerFor;
        return [.. chosen
            .Where(c => c.InsidersCheckedAt is null || c.InsidersCheckedAt <= staleBefore)
            .Take(options.InsiderChecksPerCycle)
            .Select(c => new[] { c })];
    }

    public async Task<IReadOnlyDictionary<string, IDeepEvidence>> FetchAsync(
        IReadOnlyList<DeepCheckCandidate> call, CancellationToken cancellationToken)
    {
        var address = call.Single().TokenAddress;
        return new Dictionary<string, IDeepEvidence> { [address] = await FetchAsync(address, cancellationToken) };
    }

    private async Task<InsiderStats> FetchAsync(string address, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(
            $"v1/tokens/{Uri.EscapeDataString(address)}/report", cancellationToken);

        // The source does not know this token. Remember that too, so it is not asked again every round.
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            return new InsiderStats(null, null, clock.GetUtcNow());
        }

        response.EnsureSuccessStatusCode();
        var report = await response.Content.ReadFromJsonAsync<Report>(cancellationToken);
        return new InsiderStats(report?.GraphInsidersDetected, report?.TotalHolders, clock.GetUtcNow());
    }

    private sealed record Report(int? GraphInsidersDetected, int? TotalHolders);
}

using System.Collections.Concurrent;

namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <summary>
/// What each route really costs. GMGN's documentation names lower numbers than its server charges, so a
/// refusal that shows a higher cost is remembered. Otherwise the same request would be refused every time.
/// </summary>
public sealed class GmgnCosts
{
    private readonly ConcurrentDictionary<string, int> _learned = new();

    public int Of(GmgnRequest request) => Math.Max(request.Weight, _learned.GetValueOrDefault(request.Path));

    public void Learn(string path, int cost) => _learned.AddOrUpdate(path, cost, (_, known) => Math.Max(known, cost));
}

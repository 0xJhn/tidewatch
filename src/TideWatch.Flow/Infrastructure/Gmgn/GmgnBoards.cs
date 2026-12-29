using TideWatch.Flow.Application;
using TideWatch.Flow.Domain.Coins;
using TideWatch.Flow.Domain.Narratives;

namespace TideWatch.Flow.Infrastructure.Gmgn;

public sealed class GmgnBoards(IGmgnConnection gmgn) : IBoardSource
{
    public async Task<IReadOnlyList<Coin>> GetTrendingAsync(string window, CancellationToken cancellationToken)
    {
        var answer = await gmgn.SendAsync<GmgnRank>(
            GmgnRequest.Get("/v1/market/rank", 4, ("chain", "sol"), ("interval", window), ("limit", "100")), cancellationToken);
        return GmgnCoinMapper.ToCoins(answer.Data?.Rank);
    }

    public async Task<IReadOnlyList<Coin>> GetSearchedAsync(CancellationToken cancellationToken)
    {
        var body = new Dictionary<string, object>
        {
            ["params"] = new[] { new { label = "hot-search", chain = "sol", interval = "1h", limit = 60 } },
        };
        var answer = await gmgn.SendAsync<IReadOnlyList<GmgnSearches>>(
            GmgnRequest.Post("/v1/market/hot_searches", 3, body), cancellationToken);
        return GmgnCoinMapper.ToCoins(answer.FirstOrDefault()?.Tokens);
    }

    public async Task<LaunchBoards> GetLaunchesAsync(CancellationToken cancellationToken)
    {
        var section = new { filters = new[] { "offchain", "onchain" }, launchpad_platform_v2 = true, limit = 60 };
        var body = new { version = "v2", new_creation = section, near_completion = section, completed = section };
        var answer = await gmgn.SendAsync<GmgnTrenches>(
            GmgnRequest.Post("/v1/trenches", 3, body, ("chain", "sol")), cancellationToken);

        var created = GmgnCoinMapper.ToCoins(answer.NewCreation);
        return new(
            created,
            GmgnCoinMapper.ToCoins(answer.NearCompletion ?? answer.Pump),
            GmgnCoinMapper.ToCoins(answer.Completed),
            [.. created.Where(c => c.CreatedAt is not null)
                .Select(c => new Launch(c.Address, c.Name, c.Symbol, c.Creator, c.MarketCapUsd, c.CreatedAt!.Value))]);
    }
}

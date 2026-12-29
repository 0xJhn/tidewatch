using System.Text.RegularExpressions;

namespace TideWatch.Flow.Domain.Narratives;

public sealed record Launch(string Address, string Name, string Symbol, string? Creator, decimal? MarketCapUsd, DateTimeOffset CreatedAt);

/// <param name="Creators">Different people behind these coins. One creator spamming a word is not a wave.</param>
public sealed record WordWave(string Word, int Coins, int CoinsBefore, int Creators, IReadOnlyList<Launch> Biggest);

/// <summary>
/// Spots a story before it has a theme: many different people suddenly launch coins with the same word.
/// Often the first sign that something happened on X or in the news.
/// </summary>
public static partial class WordWaves
{
    private const int FewestCreators = 3;
    private const int Shown = 20;
    private const int CoinsShown = 3;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(30);

    /// <summary>Words that are in coin names all day long and tell nothing.</summary>
    private static readonly HashSet<string> Everyday =
    [
        "the", "and", "for", "of", "to", "in", "on", "is", "my", "me", "you", "we", "it", "this", "that", "with", "from", "not", "are", "all", "just",
        "coin", "coins", "token", "tokens", "sol", "solana", "pump", "fun", "pumpfun", "meme", "memes", "memecoin", "crypto", "official", "real",
        "buy", "sell", "new", "first", "best", "inu", "test", "www", "com", "http", "https",
    ];

    public static IReadOnlyList<WordWave> Find(IEnumerable<Launch> launches, DateTimeOffset now)
    {
        var recent = launches.Where(l => l.CreatedAt > now - 2 * Window && l.CreatedAt <= now && !IsPlumbing(l))
            .SelectMany(l => WordsOf(l).Select(word => (Word: word, Launch: l)))
            .GroupBy(x => x.Word, x => x.Launch);

        return
        [
            .. recent.Select(word => Measure(word.Key, [.. word], now - Window))
                .Where(w => w.Creators >= FewestCreators && w.Coins > w.CoinsBefore)
                .OrderByDescending(w => w.Creators - w.CoinsBefore).ThenByDescending(w => w.Coins)
                .Take(Shown),
        ];
    }

    private static WordWave Measure(string word, List<Launch> launches, DateTimeOffset since)
    {
        var fresh = launches.Where(l => l.CreatedAt > since).ToList();
        return new(word, fresh.Count, launches.Count - fresh.Count,
            fresh.Select(l => l.Creator ?? l.Address).Distinct().Count(),
            [.. fresh.OrderByDescending(l => l.MarketCapUsd ?? 0).Take(CoinsShown)]);
    }

    /// <summary>Trading bots launch helper coins that warn people off by name.</summary>
    private static bool IsPlumbing(Launch launch) =>
        $"{launch.Name} {launch.Symbol}".Contains("do not buy", StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<string> WordsOf(Launch launch) =>
        Word().Matches($"{launch.Name} {launch.Symbol}".ToLowerInvariant())
            .Select(m => m.Value).Where(w => !Everyday.Contains(w)).Distinct();

    [GeneratedRegex(@"\p{L}[\p{L}\p{N}]{2,}")]
    private static partial Regex Word();
}

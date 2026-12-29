using TideWatch.Themes.Domain;

namespace TideWatch.Themes.Application;

public sealed record ThemeSuggestion(string Word, int TokenCount, IReadOnlyList<string> Examples);

/// <summary>Finds words that several recent unsorted tokens share: possibly a theme we don't have yet.</summary>
public sealed class ThemeSuggester(ITokenRepository tokens, TimeProvider clock)
{
    private const int MinTokens = 4;
    private const int MinWordLength = 3;
    private const int MaxExamples = 3;
    private static readonly TimeSpan Window = TimeSpan.FromHours(6);

    private static readonly HashSet<string> Ignored =
    [
        // Everyday words
        "about", "all", "and", "are", "but", "can", "for", "from", "get", "got", "has", "have", "her", "him", "his",
        "how", "its", "just", "like", "more", "new", "not", "now", "off", "one", "our", "out", "over", "she", "the",
        "their", "them", "they", "this", "that", "too", "was", "were", "what", "when", "who", "why", "will", "with",
        "you", "your",
        // Crypto filler
        "airdrop", "blockchain", "bsc", "buy", "cash", "chain", "coin", "coins", "crypto", "dao", "defi", "eth", "fun",
        "gem", "launch", "meme", "memecoin", "memes", "money", "moon", "official", "pump", "pumpfun", "sol", "solana",
        "swap", "test", "token", "tokens", "usd", "usdc", "usdt", "wrapped",
    ];

    public async Task<IReadOnlyList<ThemeSuggestion>> SuggestAsync(CancellationToken cancellationToken)
    {
        var unsorted = await tokens.ListUnsortedAsync(clock.GetUtcNow() - Window, cancellationToken);
        var shared = unsorted
            .SelectMany(token => MeaningfulWords(token).Select(word => (word, token)))
            .GroupBy(pair => pair.word, pair => pair.token)
            .Select(group => new ThemeSuggestion(
                group.Key, group.Count(), [.. group.Select(t => t.Name).Distinct().Take(MaxExamples)]))
            .Where(suggestion => suggestion.TokenCount >= MinTokens)
            .ToList();

        return
        [
            .. shared
                .Where(s => !shared.Any(other => IsFragment(s, other)))
                .OrderByDescending(s => s.TokenCount)
                .ThenBy(s => s.Word, StringComparer.Ordinal),
        ];
    }

    private static IEnumerable<string> MeaningfulWords(TokenAssignment token) =>
        Words.In($"{token.Name} {token.Symbol}").Distinct()
            .Where(word => word.Length >= MinWordLength && !word.All(char.IsDigit) && !Ignored.Contains(word));

    // Splitting "PEPEking" and friends also yields "pep", which only repeats what "pepe" says.
    private static bool IsFragment(ThemeSuggestion candidate, ThemeSuggestion other) =>
        candidate.Word != other.Word
        && other.Word.Contains(candidate.Word, StringComparison.Ordinal)
        && other.TokenCount >= candidate.TokenCount;
}

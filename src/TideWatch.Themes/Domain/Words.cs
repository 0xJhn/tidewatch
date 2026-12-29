using System.Text.RegularExpressions;

namespace TideWatch.Themes.Domain;

/// <summary>
/// Splits text into lower-case words. A name such as "GPTcat" or "AIAgent" can be read in more than one way,
/// so there are several readings and a phrase counts as found when any of them contains it.
/// </summary>
public sealed partial class Words
{
    private readonly string[][] _readings;

    private Words(string text) =>
        _readings = [Split(Unbroken(), text), Split(CamelCase(), text), Split(AcronymFirst(), text)];

    public static Words In(string text) => new(text);

    /// <summary>Prose mentions websites, and "goat.ai" says nothing about AI.</summary>
    public static Words InProse(string text) => new(WebAddress().Replace(text, " "));

    /// <summary>The form keywords are stored in: "AI-Agent" becomes "ai agent".</summary>
    public static string Normalize(string keyword) => string.Join(' ', Split(Unbroken(), keyword));

    public IEnumerable<string> Distinct() => _readings.SelectMany(r => r).Distinct();

    /// <param name="keyword">A normalized keyword of one or more words.</param>
    public bool Contain(string keyword)
    {
        var phrase = keyword.Split(' ');
        return _readings.Any(words => ContainsPhrase(words, phrase));
    }

    private static bool ContainsPhrase(ReadOnlySpan<string> words, ReadOnlySpan<string> phrase) =>
        words.IndexOf(phrase) >= 0;

    private static string[] Split(Regex pattern, string text) =>
        [.. pattern.Matches(text).Select(m => m.Value.ToLowerInvariant())];

    [GeneratedRegex(@"[\p{L}\p{M}\p{N}]+")]
    private static partial Regex Unbroken();

    // "AIAgent" -> AI Agent
    [GeneratedRegex(@"\p{Lu}+(?!\p{Ll})|\p{Lu}?\p{Ll}+|\p{N}+|[\p{Lo}\p{Lm}\p{Lt}\p{M}]+")]
    private static partial Regex CamelCase();

    // "GPTcat" -> GPT cat
    [GeneratedRegex(@"\p{Lu}{2,}|\p{Lu}?\p{Ll}+|\p{Lu}|\p{N}+|[\p{Lo}\p{Lm}\p{Lt}\p{M}]+")]
    private static partial Regex AcronymFirst();

    [GeneratedRegex(@"(https?://|www\.)\S+|\b[\w-]+\.(ai|app|co|com|dev|fun|gg|io|me|net|org|xyz)\b(/\S*)?", RegexOptions.IgnoreCase)]
    private static partial Regex WebAddress();
}

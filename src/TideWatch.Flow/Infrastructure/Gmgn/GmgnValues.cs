using System.Text.RegularExpressions;
using TideWatch.ServiceDefaults.Solana;

namespace TideWatch.Flow.Infrastructure.Gmgn;

/// <summary>Turns GMGN's raw values into ones that are safe to use.</summary>
internal static partial class GmgnValues
{
    /// <summary>Times come in seconds on most routes and in milliseconds on some. Zero means "never".</summary>
    public static DateTimeOffset? Time(decimal? value) => value switch
    {
        > 0 and < 100_000_000_000 => DateTimeOffset.FromUnixTimeSeconds((long)value),
        >= 100_000_000_000 and < 100_000_000_000_000 => DateTimeOffset.FromUnixTimeMilliseconds((long)value),
        _ => null,
    };

    public static int Count(decimal? value) => (int)Math.Clamp(value ?? 0, 0, int.MaxValue);

    /// <summary>An X profile or post. It can arrive as a full link, a handle or "handle/status/123".</summary>
    public static string? XUrl(string? value)
    {
        if (value is null)
        {
            return null;
        }

        if (XPath().IsMatch(value))
        {
            return $"https://x.com/{value}";
        }

        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri is { Scheme: "https", Host: "x.com" or "twitter.com" } ? value : null;
    }

    public static string? XHandle(string? value) => value is not null && Handle().IsMatch(value) ? value : null;

    public static string? Link(string? value) => Untrusted.Link(value);

    [GeneratedRegex(@"\A\w{1,15}(/status/\d+|/communities/\d+)?\z")]
    private static partial Regex XPath();

    [GeneratedRegex(@"\A\w{1,15}\z")]
    private static partial Regex Handle();
}

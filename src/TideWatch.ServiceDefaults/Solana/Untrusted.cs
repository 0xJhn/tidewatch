using System.Text.RegularExpressions;

namespace TideWatch.ServiceDefaults.Solana;

/// <summary>Cleans values that strangers can set before they enter the service.</summary>
public static partial class Untrusted
{
    /// <summary>Drops control characters, which Postgres rejects or which only hide text. Empty becomes null.</summary>
    public static string? Text(string? value)
    {
        var clean = value is null ? "" : string.Concat(value.Where(c => !char.IsControl(c) || c == '\n')).Trim();
        return clean.Length == 0 ? null : clean;
    }

    public static string? Link(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps ? value : null;

    public static bool IsSolanaAddress(string? value) => value is not null && Base58().IsMatch(value);

    [GeneratedRegex(@"\A[1-9A-HJ-NP-Za-km-z]{32,44}\z")]
    private static partial Regex Base58();
}

using System.Text;

namespace TideWatch.Themes.Domain;

public static class SafeText
{
    /// <summary>
    /// Shortens text written by strangers and removes what a database or log can choke on:
    /// control characters and broken surrogate pairs.
    /// </summary>
    public static string Clean(string? text, int maxLength)
    {
        var clean = new StringBuilder();
        foreach (var rune in (text ?? "").EnumerateRunes())
        {
            if (clean.Length + rune.Utf16SequenceLength > maxLength)
            {
                break;
            }

            clean.Append(Rune.IsControl(rune) ? " " : rune.ToString());
        }

        return clean.ToString().Trim();
    }
}

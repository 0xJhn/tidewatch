using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using TideWatch.ServiceDefaults.Solana;

namespace TideWatch.Flow.Infrastructure.Gmgn;

public sealed record GmgnAnswer<T>(int Code, T? Data);

/// <summary>
/// Reads GMGN's JSON. The same amount can arrive as a number, as text or as "", and a yes can be true, 1 or "1".
/// Whatever makes no sense becomes null, so one odd field never costs us a whole list.
/// </summary>
public static class GmgnJson
{
    public static JsonSerializerOptions Options { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new LenientDecimal(), new LenientBool(), new CleanText() },
    };

    private sealed class LenientDecimal : JsonConverter<decimal?>
    {
        public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Number:
                    return reader.TryGetDecimal(out var number) ? number : null;
                case JsonTokenType.String:
                    return Parse(reader.GetString());
                default:
                    reader.Skip();
                    return null;
            }
        }

        public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options) => throw new NotSupportedException();

        private static decimal? Parse(string? text) =>
            decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    private sealed class LenientBool : JsonConverter<bool?>
    {
        public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.True:
                    return true;
                case JsonTokenType.False:
                    return false;
                case JsonTokenType.Number:
                    return reader.TryGetInt32(out var number) ? number != 0 : null;
                case JsonTokenType.String:
                    return reader.GetString() switch { "1" or "true" => true, "0" or "false" => false, _ => null };
                default:
                    reader.Skip();
                    return null;
            }
        }

        public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options) => throw new NotSupportedException();
    }

    /// <summary>Names, handles and call texts are written by strangers, so all of them are cleaned on the way in.</summary>
    private sealed class CleanText : JsonConverter<string>
    {
        private const int Longest = 500;

        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.String:
                    var text = Untrusted.Text(reader.GetString());
                    return text?.Length > Longest ? text[..Longest] : text;
                case JsonTokenType.Number:
                    return reader.TryGetDecimal(out var number) ? number.ToString(CultureInfo.InvariantCulture) : null;
                default:
                    reader.Skip();
                    return null;
            }
        }

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => throw new NotSupportedException();
    }
}

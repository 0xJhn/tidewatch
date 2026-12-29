using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TideWatch.Discovery.Infrastructure.DexScreener;

/// <summary>Reads DEX Screener's JSON, where any field can be missing and token text can be malformed.</summary>
internal static class DexScreenerJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new LenientDecimalConverter() },
    };

    /// <summary>Reads an array one item at a time, so one broken item does not cost us the rest.</summary>
    public static IReadOnlyList<T> ReadItems<T>(JsonElement array) where T : class
    {
        if (array.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException($"DEX Screener sent {array.ValueKind} where a list was expected.");
        }

        return [.. array.EnumerateArray().Select(TryRead<T>).OfType<T>()];
    }

    private static T? TryRead<T>(JsonElement item) where T : class
    {
        try
        {
            return item.Deserialize<T>(Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Prices come as strings and other amounts as numbers. Anything unusable becomes null.</summary>
    private sealed class LenientDecimalConverter : JsonConverter<decimal?>
    {
        public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Number:
                    return reader.TryGetDecimal(out var number) ? number : null;
                case JsonTokenType.String:
                    return decimal.TryParse(
                        reader.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var text) ? text : null;
                default:
                    reader.Skip();
                    return null;
            }
        }

        public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options) =>
            throw new NotSupportedException();
    }
}

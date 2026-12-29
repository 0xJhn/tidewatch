using System.IO.Compression;
using System.Text.Json;

namespace TideWatch.Radar.Domain.Themes;

/// <summary>
/// Packs a snapshot's tokens small, as thousands of snapshots are kept. This is not a value converter on
/// purpose: the in-memory database runs those for every row of a table on every query.
/// </summary>
public static class PackedTokens
{
    public static byte[] Pack(IReadOnlyList<TokenReading> tokens)
    {
        using var buffer = new MemoryStream();
        using (var brotli = new BrotliStream(buffer, CompressionLevel.Fastest))
        {
            JsonSerializer.Serialize(brotli, tokens, JsonSerializerOptions.Web);
        }

        return buffer.ToArray();
    }

    public static IReadOnlyList<TokenReading> Unpack(byte[] packed)
    {
        using var brotli = new BrotliStream(new MemoryStream(packed), CompressionMode.Decompress);
        return JsonSerializer.Deserialize<List<TokenReading>>(brotli, JsonSerializerOptions.Web)!;
    }
}

using System.IO.Compression;

namespace Api.Ingestion;

// Codec du RawPayload : flux JSONL brut (string/UTF-8) <-> BLOB gzip stocké en base.
// Taux mesuré ~56x sur une vraie capture (flux très répétitif).
public static class RawPayloadCodec
{
    public static byte[] Compress(string rawJsonL)
    {
        byte[] data = System.Text.Encoding.UTF8.GetBytes(rawJsonL);
        using MemoryStream output = new();
        using (GZipStream gzip = new(output, CompressionLevel.Optimal))
        {
            gzip.Write(data, 0, data.Length);
        }
        return output.ToArray();
    }

    public static string Decompress(byte[] blob)
    {
        using MemoryStream input = new(blob);
        using GZipStream gzip = new(input, CompressionMode.Decompress);
        using StreamReader reader = new(gzip, System.Text.Encoding.UTF8);
        return reader.ReadToEnd();
    }
}

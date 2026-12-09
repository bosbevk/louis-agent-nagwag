using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nagwag.Devices.Drivers.InfraredLights.History;

/// <summary>
/// A record saved with a SHA-256 of its body, so a file that was changed, cut short or isn't one reads as no record
/// at all, never as a different one.
/// </summary>
internal static class SealedFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>The record's bytes as they are saved, its body beside its checksum.</summary>
    public static byte[] Seal<T>(T record)
    {
        var body = JsonSerializer.Serialize(record, Options);
        var sealedBody = new SealedBody(body, ChecksumOf(body));
        return JsonSerializer.SerializeToUtf8Bytes(sealedBody, Options);
    }

    /// <summary>Opens a sealed record, or answers no when the bytes aren't one or its checksum doesn't match.</summary>
    public static bool TryOpen<T>(byte[] bytes, [NotNullWhen(true)] out T? record) where T : class
    {
        record = null;
        try
        {
            var sealedBody = JsonSerializer.Deserialize<SealedBody>(bytes, Options);
            if (sealedBody is null || sealedBody.Sha256 != ChecksumOf(sealedBody.Body))
                return false;

            record = JsonSerializer.Deserialize<T>(sealedBody.Body, Options);
            return record is not null;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>The body's SHA-256, in lower-case hex.</summary>
    private static string ChecksumOf(string body) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(body)));

    /// <summary>A record's JSON, kept as text so its checksum is over exactly the bytes saved.</summary>
    private sealed record SealedBody(string Body, string Sha256);
}

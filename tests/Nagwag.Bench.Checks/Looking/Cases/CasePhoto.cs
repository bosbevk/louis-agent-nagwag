using System.Text.Json.Serialization;

namespace Nagwag.Bench.Checks.Looking.Cases;

/// <summary>One photo of a case.</summary>
/// <param name="File">Its file, beside the cases file.</param>
/// <param name="At">How many seconds into the case it was taken.</param>
public sealed record CasePhoto(string File, double At)
{
    /// <summary>In a same case, whether the person in it is man 1.</summary>
    [JsonPropertyName("man1")]
    public bool IsManOne { get; init; } = true;

    /// <summary>The file's bytes, once read.</summary>
    [JsonIgnore]
    public ReadOnlyMemory<byte> Bytes { get; init; }

    /// <summary>Its width in pixels.</summary>
    [JsonIgnore]
    public int Width { get; init; }

    /// <summary>Its height in pixels.</summary>
    [JsonIgnore]
    public int Height { get; init; }

    /// <summary>Its media type, told from its bytes.</summary>
    [JsonIgnore]
    public string MediaType { get; init; } = "";
}

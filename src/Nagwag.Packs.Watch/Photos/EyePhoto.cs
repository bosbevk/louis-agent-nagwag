namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// One photo an Eye took, a whole JPEG, and the Eye's own sentence about it: when it was taken and where the camera
/// faced. That sentence is text from outside.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record EyePhoto(ReadOnlyMemory<byte> Jpeg, string Said)
{
    /// <summary>The photo's size, for a log say, and nothing the Eye said.</summary>
    public override string ToString() => $"{nameof(EyePhoto)}, {Jpeg.Length} bytes";
}

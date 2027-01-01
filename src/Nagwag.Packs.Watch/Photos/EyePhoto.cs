using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// One photo an Eye took, a whole JPEG, and the Eye's own sentence about it: when it was taken and where the camera
/// faced. That sentence is text from outside.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record EyePhoto(ReadOnlyMemory<byte> Jpeg, string Said)
{
    /// <summary>Where this still was in the camera's order of asks in this chat.</summary>
    public long CaptureSequence { get; init; }

    /// <summary>When the ask went out on the desktop's steady clock, to judge an observation's age.</summary>
    internal long? AskedAt { get; init; }

    /// <summary>When it was here whole, on that same clock.</summary>
    internal long? CameAt { get; init; }

    /// <summary>The same object in every copy of this photo, such as one with marks, and in no other photo.</summary>
    internal object Identity { get; } = new();

    /// <summary>
    /// What the Eye told of the strip under it, or none when it told nothing that can be read or that fits the picture.
    /// </summary>
    public StripReply? Strip { get; init; }

    /// <summary>When the Eye says it took it, in UTC; none when it didn't say in a way that can be read.</summary>
    public DateTimeOffset? TakenAt { get; init; }

    /// <summary>
    /// Whether the camera had just opened and not settled on the light yet, so the colours may be wrong. Nobody is
    /// doubted by such a photo.
    /// </summary>
    public bool IsLightUnsettled { get; init; }

    /// <summary>
    /// Whether it comes from the photos kept on this computer. An older one may have a strip nobody noted.
    /// </summary>
    public bool IsKept { get; init; }

    /// <summary>The photo as a model reads it.</summary>
    public PictureToRead ToPictureToRead() => new(Jpeg, Strip);

    /// <summary>The photo's size, for a log say, and nothing the Eye said.</summary>
    public override string ToString() => $"{nameof(EyePhoto)}, {Jpeg.Length} bytes";
}

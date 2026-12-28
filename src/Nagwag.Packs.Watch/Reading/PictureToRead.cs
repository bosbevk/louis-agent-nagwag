using Nagwag.Devices.Contract.Camera.Strip;

namespace Nagwag.Packs.Watch.Reading;

/// <summary>One picture for a model to read, with what its Eye told of a strip under it, or none.</summary>
/// <param name="Jpeg">The picture.</param>
/// <param name="Strip">What the Eye told of the strip under it; none when it told nothing.</param>
/// <param name="IsPart">Whether it shows one part of what the camera sees, and not the whole of it.</param>
/// <param name="IsLightened">Whether our program made its dark parts lighter.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PictureToRead(ReadOnlyMemory<byte> Jpeg, StripReply? Strip, bool IsPart = false,
    bool IsLightened = false)
{
    /// <summary>
    /// How many of its lowest rows are a strip and not the photo; none when no strip we can believe lies under it.
    /// </summary>
    public int StripRows => Strip is { } strip && strip.IsUnderThePhoto() ? strip.StripRows : 0;
}

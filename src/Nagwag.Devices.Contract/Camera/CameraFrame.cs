using System.Text.Json.Serialization;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Camera;

/// <summary>
/// One picture a camera took, as JPEG bytes, when it was taken and what the camera says of how. It keeps a copy of its
/// own, so the driver may reuse its buffer the moment <see cref="ICamera.CaptureAsync"/> returns.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0046-dates-are-utc.md">the framework's ADR 0046: dates are UTC</seealso>
public sealed record CameraFrame
{
    private readonly byte[] _jpeg;

    /// <summary>A picture copied from the driver's bytes. A picture of no bytes is refused.</summary>
    public CameraFrame(ReadOnlySpan<byte> jpeg, DateTimeOffset takenAtUtc, PictureReading reading)
    {
        ArgumentOutOfRangeException.ThrowIfZero(jpeg.Length, nameof(Jpeg));

        // The copy is made here, in the driver's call, so nothing the driver does to its buffer later reaches it.
        _jpeg = [.. jpeg];
        TakenAtUtc = takenAtUtc;
        Reading = reading;
    }

    /// <summary>The picture, to be read and never changed.</summary>
    public ReadOnlyMemory<byte> Jpeg => _jpeg;

    /// <summary>The moment the camera took it.</summary>
    [JsonConverter(typeof(UtcTimeConverter))]
    public DateTimeOffset TakenAtUtc { get; }

    /// <summary>What the camera says of how it took it.</summary>
    public PictureReading Reading { get; }

    /// <summary>
    /// Whether the camera hadn't settled on the light yet, so the picture may be too dark or too bright. No reply to a
    /// caller says it.
    /// </summary>
    public bool IsLightUnsettled { get; init; }

    /// <summary>The same photo with other bytes, such as one with a strip under it.</summary>
    public CameraFrame CopyWithJpeg(ReadOnlySpan<byte> jpeg) =>
        new(jpeg, TakenAtUtc, Reading) { IsLightUnsettled = IsLightUnsettled };
}

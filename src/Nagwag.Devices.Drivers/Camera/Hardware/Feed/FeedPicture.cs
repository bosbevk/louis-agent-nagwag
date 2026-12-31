namespace Nagwag.Devices.Drivers.Camera.Hardware.Feed;

/// <summary>
/// One picture an open camera gave: its JPEG's bytes, to be read and never changed, and when its sensor took it, as a
/// timestamp of the device's own <see cref="TimeProvider"/>. That count runs from the board's boot and never jumps when
/// its clock is corrected, so a picture's age, or whether it came after a call, is asked of it alone.
/// </summary>
public sealed record FeedPicture(byte[] Jpeg, long SensorTimestamp)
{
    /// <summary>
    /// How warm the camera's own chip said it was with this picture, in °C and just as it was given, or none when it
    /// didn't say.
    /// </summary>
    public double? SensorCelsius { get; init; }

    /// <summary>
    /// Whether the camera said with this picture that it had settled on the light. One that didn't say hasn't.
    /// </summary>
    public bool HasLightSettled { get; init; }

    /// <summary>
    /// How much the camera made of the light in this picture, to be set beside another's, or none when it didn't say.
    /// </summary>
    public double? Light { get; init; }
}

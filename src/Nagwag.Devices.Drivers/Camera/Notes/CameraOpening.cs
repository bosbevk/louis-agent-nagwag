namespace Nagwag.Devices.Drivers.Camera.Notes;

/// <summary>How one opening of the camera went, for whoever held it open.</summary>
/// <param name="BeganAt">When it began, in UTC.</param>
/// <param name="FirstPicture">How long it took until the first picture was given; none when none ever was.</param>
/// <param name="LightSettled">How long until one in settled light was; none when it closed before that.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record CameraOpening(DateTimeOffset BeganAt, TimeSpan? FirstPicture, TimeSpan? LightSettled);

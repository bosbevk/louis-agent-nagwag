namespace Nagwag.Devices.Service.Messages.Camera.Holes.Notes.Openings;

/// <summary>
/// An opening whose light never settled: when it began, in UTC as ISO 8601, and the seconds until its first picture.
/// </summary>
public sealed record CameraOpenedUnsettledHoles(string BeganAtUtc, string FirstPicture);

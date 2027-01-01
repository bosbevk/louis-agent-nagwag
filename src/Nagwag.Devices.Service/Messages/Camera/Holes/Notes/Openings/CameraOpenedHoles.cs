namespace Nagwag.Devices.Service.Messages.Camera.Holes.Notes.Openings;

/// <summary>
/// An opening that came to its end: when it began, in UTC as ISO 8601, and the seconds until its first picture and
/// until its light had settled.
/// </summary>
public sealed record CameraOpenedHoles(string BeganAtUtc, string FirstPicture, string LightSettled);

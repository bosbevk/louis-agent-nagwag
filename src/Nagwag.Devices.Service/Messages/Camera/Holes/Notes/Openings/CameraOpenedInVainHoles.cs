namespace Nagwag.Devices.Service.Messages.Camera.Holes.Notes.Openings;

/// <summary>An opening that gave no picture: when it began, in UTC as ISO 8601.</summary>
public sealed record CameraOpenedInVainHoles(string BeganAtUtc);

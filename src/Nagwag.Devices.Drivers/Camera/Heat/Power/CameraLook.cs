namespace Nagwag.Devices.Drivers.Camera.Heat.Power;

/// <summary>
/// One look at the camera's power, from the moment somebody asked for it. It holds how many beginnings and ends of the
/// camera's programs had been heard by then, so a look that a program came in between of can be told.
/// </summary>
internal sealed record CameraLook(int HeardBefore);

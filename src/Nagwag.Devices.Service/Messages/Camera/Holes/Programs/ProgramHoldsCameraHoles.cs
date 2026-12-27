namespace Nagwag.Devices.Service.Messages.Camera.Holes.Programs;

/// <summary>
/// Somebody else's program at the camera: its name, cleaned, its number, and its memory in the first look at it and in
/// the last.
/// </summary>
public sealed record ProgramHoldsCameraHoles(string Program, int Pid, string FirstBytes, string SecondBytes);

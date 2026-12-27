namespace Nagwag.Devices.Drivers.Camera.Hardware;

/// <summary>
/// Another camera program that was seen on the board: its name, its number, and how much memory it held in the first
/// look at it and in the last, each none when nobody could read it or there was no second look.
/// </summary>
/// <remarks>The name is somebody else's words, for the device's own log alone, cleaned and cut short there.</remarks>
public sealed record SeenProgram(string Name, int Id, long? FirstBytes, long? LastBytes);

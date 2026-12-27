namespace Nagwag.Devices.Contract.Camera;

/// <summary>
/// The camera took no picture because it was busy with another one, or was just starting or closing, and it may be
/// asked again in a few seconds. It says nothing against the camera, so no part is marked down for it.
/// </summary>
public sealed class CameraBusyException : Exception;

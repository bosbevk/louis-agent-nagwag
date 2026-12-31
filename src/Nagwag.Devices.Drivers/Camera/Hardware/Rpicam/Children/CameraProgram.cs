namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;

/// <summary>One of the board's camera programs: where it stands, and whether it can be asked to end.</summary>
internal sealed record CameraProgram(string Path, bool CanBeAsked)
{
    /// <summary>Starts it with these arguments, or throws why it couldn't.</summary>
    public ICameraChild Start(IReadOnlyList<string> arguments) => new ProcessCameraChild(Path, arguments, CanBeAsked);
}

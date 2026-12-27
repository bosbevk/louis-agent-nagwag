namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;

/// <summary>A program that runs on the board, by the number and the name the system gives it.</summary>
internal sealed record RunningProgram(int Id, string Name)
{
    /// <summary>The two as the system's own list shows them, for the device's log.</summary>
    public string Line => $"{Id} {Name}";
}

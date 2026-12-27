namespace Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;

/// <summary>
/// A camera's driver that watches how warm its camera and the Eye's small computer get, and can say so. Asking it
/// reads no thermometer and takes no photo: it answers at once with what it knows.
/// </summary>
public interface IReportsWarmth
{
    /// <summary>
    /// Both temperatures, the limits they are held to, what those let the camera do and its last stop, all as they
    /// stand at one moment.
    /// </summary>
    WarmthReply ReadWarmth();
}

using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

/// <summary>
/// What a camera says of its own heat, as a test handles it: a still with a temperature or without, and a switch that
/// is on, off, unreadable, failing or hanging, whichever camera it is.
/// </summary>
public interface ICameraReadingsRig : IDisposable
{
    /// <summary>The switch of this camera's power.</summary>
    ICameraPower Power { get; }

    /// <summary>How many reads have reached the switch, one that hangs included.</summary>
    int StartedReads { get; }

    /// <summary>Takes one more still with this same camera, whose chip says it is this warm, or nothing.</summary>
    Task<CameraStill> TakeStillAsync(double? celsius);

    /// <summary>Gives the camera its power from now on.</summary>
    void SwitchOn();

    /// <summary>Takes the camera's power away from now on.</summary>
    void SwitchOff();

    /// <summary>Makes the switch unreadable from now on, as one that is gone is.</summary>
    void Refuse();

    /// <summary>Makes every read of the switch throw, as none should, until it is switched or refuses.</summary>
    void FailReads();

    /// <summary>Makes the next read of the switch hang until let go. The task is done once that read is in.</summary>
    Task HangNextRead();

    /// <summary>Lets the read that hangs go on, if one does.</summary>
    void LetGo();
}

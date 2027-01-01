using LouisAgent.Choices;

namespace Nagwag.Devices.Drivers.Camera.Notes;

/// <summary>
/// What the camera's driver found, as a code the program can log in its own words: a still that failed or came back
/// after one, an open camera that was lost, one that stays on with no program, somebody else's program at it, the one
/// still of a camera that has cooled down, an opening with its times, a round over its heat that broke, a child the
/// stop couldn't see gone, and a sensor time missing or outside the call.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum CameraFinding
{
    /// <summary>A still failed, for the cause its port named.</summary>
    [WireName("still_failed")] StillFailed,

    /// <summary>A still came back after one had failed, so the module proved itself again.</summary>
    [WireName("module_proved_again")] ModuleProvedAgain,

    /// <summary>The stop's deadline passed with a still's child not seen gone.</summary>
    [WireName("child_outlived_stop")] ChildOutlivedStop,

    /// <summary>The port stopped giving the sensor's time, so pictures are stamped with the reading before.</summary>
    [WireName("sensor_time_missing")] SensorTimeMissing,

    /// <summary>The port gave a sensor time outside the call, so the picture is stamped with the one before.</summary>
    [WireName("sensor_time_outside_call")] SensorTimeOutsideCall,

    /// <summary>An open camera failed, for the cause its port named, whether or not anyone waited.</summary>
    [WireName("camera_lost")] CameraLost,

    /// <summary>The camera stays switched on, though no program of it is there any more.</summary>
    [WireName("stays_on")] StaysOn,

    /// <summary>A look found somebody else's camera program there, which holds up every still.</summary>
    [WireName("another_program")] AnotherProgram,

    /// <summary>
    /// A camera that was stopped, too hot or with nobody able to tell, has rested and took one still for itself alone.
    /// </summary>
    [WireName("cooling_photo_taken")] CoolingPhotoTaken,

    /// <summary>A round of the watch over the camera's heat broke, so nobody knows what its look found.</summary>
    [WireName("round_broke")] RoundBroke,

    /// <summary>The camera was opened for somebody to hold, told once its light has settled or it has ended.</summary>
    [WireName("opened")] Opened
}

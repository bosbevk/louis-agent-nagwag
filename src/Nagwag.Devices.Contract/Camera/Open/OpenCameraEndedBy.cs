namespace Nagwag.Devices.Contract.Camera.Open;

/// <summary>What ended a hold on an open camera.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum OpenCameraEndedBy
{
    /// <summary>Its owner let it go.</summary>
    Asked,

    /// <summary>Its owner let it go because of the device's state.</summary>
    State,

    /// <summary>
    /// Its owner said nothing for too long, or the moment came until which it was held, so the camera let go by itself.
    /// </summary>
    Silence,

    /// <summary>It got too warm to stay open, or nobody could tell how warm it was.</summary>
    Heat,

    /// <summary>Its program died, fell silent, sent something broken or wouldn't end.</summary>
    Lost,

    /// <summary>The camera itself was stopped, as the device does when it ends.</summary>
    Stopped
}

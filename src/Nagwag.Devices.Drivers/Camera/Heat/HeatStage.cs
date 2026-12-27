namespace Nagwag.Devices.Drivers.Camera.Heat;

/// <summary>What the heat leaves the camera free to do.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum HeatStage
{
    // From the best to the worst, so the worse of two is the greater one.
    /// <summary>Cool enough: the camera may stay open.</summary>
    Normal,

    /// <summary>Too warm: the camera takes one photo at a time, and fewer of them.</summary>
    Warm,

    /// <summary>Neither chip can be read: the camera takes none, though nothing was read too hot.</summary>
    BothLost,

    /// <summary>Too hot: the camera takes none.</summary>
    Stopped
}

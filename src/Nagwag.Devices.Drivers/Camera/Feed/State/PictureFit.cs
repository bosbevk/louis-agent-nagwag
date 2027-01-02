namespace Nagwag.Devices.Drivers.Camera.Feed.State;

/// <summary>Whom a picture of the open camera is for, by the light it was taken in.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum PictureFit
{
    /// <summary>Nothing can be seen in it, so it only proves that the camera works.</summary>
    NearlyBlack,

    /// <summary>
    /// The light still settles. Whoever holds the camera open gets it, and a single photo waits for a better one.
    /// </summary>
    Settling,

    /// <summary>It is for everybody.</summary>
    Good
}

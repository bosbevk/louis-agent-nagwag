namespace Nagwag.Devices.Drivers.Camera.Feed;

/// <summary>What a caller waits on the camera for, which says whether its call may open it and keep it open.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum WaitPurpose
{
    /// <summary>A picture, which never opens the camera.</summary>
    Picture,

    /// <summary>A proof of the module, which may open the camera and closes it again after its picture.</summary>
    Proof,

    /// <summary>An opening, which may open the camera and keeps it open after its picture.</summary>
    Opening
}

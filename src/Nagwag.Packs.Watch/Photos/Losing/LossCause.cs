using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Photos.Losing;

/// <summary>Why a photo of the watch was lost, in the one or two words a small line has room for.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum LossCause
{
    /// <summary>The Eye couldn't be reached.</summary>
    [WireName("network")] Network,

    /// <summary>The Eye's memory had no room for it until it was fetched.</summary>
    [WireName("Eye's memory full")] EyeFull,

    /// <summary>The Eye couldn't put its strip on it, or not in time.</summary>
    [WireName("Eye too slow")] EyeSlow,

    /// <summary>It alone takes more room than the Eye has for all of them.</summary>
    [WireName("too large")] TooLarge,

    /// <summary>The camera failed, or had to rest.</summary>
    [WireName("camera")] Camera,

    /// <summary>The camera was too warm to go on.</summary>
    [WireName("too warm")] TooWarm,

    /// <summary>What came wasn't a whole photo.</summary>
    [WireName("damaged")] Damaged,

    /// <summary>The disk here had no room for it.</summary>
    [WireName("disk full")] DiskFull,

    /// <summary>The disk here couldn't be written to.</summary>
    [WireName("disk")] DiskFailed,

    /// <summary>The disk here took so long that too many photos waited for it.</summary>
    [WireName("disk too slow")] DiskSlow,

    /// <summary>The Eye was started again, and what it held was gone.</summary>
    [WireName("Eye restarted")] EyeRestarted,

    /// <summary>Nobody knows any more.</summary>
    [WireName("unknown")] Unknown
}

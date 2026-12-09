namespace Nagwag.Devices.Drivers.InfraredLights.Commissioning;

/// <summary>What a recommissioning came to, so the person is never told a wrong thing.</summary>
public enum RecommissioningAnswer
{
    /// <summary>The new generation is committed on the disk, and the lockout is cleared.</summary>
    Done,

    /// <summary>Nothing was cleared: the hardware wasn't safe, or a save failed before the commit.</summary>
    Failed,

    /// <summary>Only the commit's last sync failed: the lockout holds now, and the next start decides.</summary>
    Uncertain
}

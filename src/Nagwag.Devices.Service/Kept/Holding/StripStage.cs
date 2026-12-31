namespace Nagwag.Devices.Service.Kept.Holding;

/// <summary>How far a held photo is on its way to its strip.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum StripStage
{
    /// <summary>Nobody has taken it for its strip yet.</summary>
    Waiting,

    /// <summary>Somebody has.</summary>
    BeingDrawn,

    /// <summary>It has its strip.</summary>
    Drawn
}

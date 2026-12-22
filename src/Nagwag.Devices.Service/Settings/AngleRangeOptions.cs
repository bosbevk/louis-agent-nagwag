using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.Settings;

/// <summary>
/// One axis's range from the camera's settings, -35 to 35 unless set. The camera's validator checks it before any
/// part reads it as a range.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record AngleRangeOptions
{
    /// <summary>The lowest angle the axis may be turned to, in degrees.</summary>
    public int MinDegrees { get; init; } = -35;

    /// <summary>The highest angle the axis may be turned to, in degrees.</summary>
    public int MaxDegrees { get; init; } = 35;

    /// <summary>
    /// The range these settings ask for, whatever the axis can turn. A method, so the strict binding never takes it
    /// for a key.
    /// </summary>
    public AngleRange ToRange() => new(MinDegrees, MaxDegrees);

    /// <summary>
    /// The range in force on an axis that can turn this far: the settings, each end kept within the reach.
    /// </summary>
    public AngleRange Within(AngleRange reach) => new(reach.Nearest(MinDegrees), reach.Nearest(MaxDegrees));
}

using Nagwag.Devices.Contract.Aim;

namespace Nagwag.Devices.Service.Settings;

/// <summary>
/// The angles this camera may be aimed at, from its settings, each axis on its own. They may narrow what the camera
/// can move, never widen it: how far it can move at all is the camera's own, in code.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record CameraOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Camera";

    /// <summary>How far the camera may pan, left to right.</summary>
    public AngleRangeOptions Pan { get; init; } = new();

    /// <summary>How far the camera may tilt, down to up.</summary>
    public AngleRangeOptions Tilt { get; init; } = new();

    /// <summary>
    /// The two ranges these settings allow, as one reach, read apart from the camera's own. A method, so the strict
    /// binding never takes it for a key.
    /// </summary>
    public AimReach ToReach() => new(Pan.ToRange(), Tilt.ToRange());

    /// <summary>The settings of this axis.</summary>
    public AngleRangeOptions For(AimAxis axis) => axis switch
    {
        AimAxis.Pan => Pan,
        AimAxis.Tilt => Tilt,
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
    };

    /// <summary>The key that sets this axis's lowest angle, such as Camera:Tilt:MinDegrees.</summary>
    public static string MinKeyOf(AimAxis axis) =>
        $"{Section}:{PropertyOf(axis)}:{nameof(AngleRangeOptions.MinDegrees)}";

    /// <summary>The key that sets this axis's highest angle, such as Camera:Tilt:MaxDegrees.</summary>
    public static string MaxKeyOf(AimAxis axis) =>
        $"{Section}:{PropertyOf(axis)}:{nameof(AngleRangeOptions.MaxDegrees)}";

    /// <summary>The name of the property that holds this axis's settings, as its key spells it.</summary>
    private static string PropertyOf(AimAxis axis) => axis switch
    {
        AimAxis.Pan => nameof(Pan),
        AimAxis.Tilt => nameof(Tilt),
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
    };
}

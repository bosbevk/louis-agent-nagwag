using Microsoft.Extensions.Options;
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

    /// <summary>The key that sets how long a picture or a scene read may take.</summary>
    public const string CaptureDeadlineKey = $"{Section}:{nameof(CaptureDeadline)}";

    /// <summary>The key that sets how long an aim may take.</summary>
    public const string AimDeadlineKey = $"{Section}:{nameof(AimDeadline)}";

    /// <summary>How far the camera may pan, left to right.</summary>
    public AngleRangeOptions Pan { get; init; } = new();

    /// <summary>How far the camera may tilt, down to up.</summary>
    public AngleRangeOptions Tilt { get; init; } = new();

    /// <summary>
    /// How long a picture or a scene read may take before its caller is let go and the module marked down. Provisional
    /// until the camera's first bench run measures a capture.
    /// </summary>
    public TimeSpan CaptureDeadline { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long an aim may take, a caller's or the controller's own, before its caller is let go and the head marked
    /// down. Provisional until a head with a motor is measured.
    /// </summary>
    public TimeSpan AimDeadline { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The two ranges in force on a camera with this reach: each axis's settings kept within what that axis can turn,
    /// so they never come out wider than the camera's own. A method, so the strict binding never takes it for a key.
    /// </summary>
    public AimReach Within(AimReach reach) => new(Pan.Within(reach.Pan), Tilt.Within(reach.Tilt));

    /// <summary>
    /// Adds these settings to a program, bound from their section strictly: a key under it that no setting has stops
    /// the start instead of being dropped, so a narrowed range can't silently widen back.
    /// </summary>
    public static OptionsBuilder<CameraOptions> AddTo(IServiceCollection services) =>
        services.AddOptions<CameraOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true);

    /// <summary>The two keys that set this axis, such as Camera:Tilt:MinDegrees and Camera:Tilt:MaxDegrees.</summary>
    public static AxisKeys KeysOf(AimAxis axis) =>
        new(
            $"{Section}:{PropertyOf(axis)}:{nameof(AngleRangeOptions.MinDegrees)}",
            $"{Section}:{PropertyOf(axis)}:{nameof(AngleRangeOptions.MaxDegrees)}");

    /// <summary>An axis's two keys, the one that sets its lowest angle and the one that sets its highest.</summary>
    public sealed record AxisKeys(string Min, string Max);

    /// <summary>The name of the property that holds this axis's settings, as its key spells it.</summary>
    private static string PropertyOf(AimAxis axis) => axis switch
    {
        AimAxis.Pan => nameof(Pan),
        AimAxis.Tilt => nameof(Tilt),
        _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, null)
    };
}

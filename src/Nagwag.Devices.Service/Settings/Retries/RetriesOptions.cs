using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Devices.Drivers.Gpio;

namespace Nagwag.Devices.Service.Settings.Retries;

/// <summary>
/// How long the device waits before it tries a lost or failed thing again, how often it does, and how long it waits
/// for the board's pins to be let go, from the device's settings.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record RetriesOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Retries";

    /// <summary>The first wait once the flow to the siren's board is lost, each later one twice as long.</summary>
    public TimeSpan BoardFirstWait { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>No longer than a second, so a lost flow is tried again within a second.</summary>
    public static AllowedRange<TimeSpan> BoardFirstWaitRange { get; } =
        new(TimeSpan.FromSeconds(0.5), TimeSpan.FromSeconds(1));

    /// <summary>The longest wait between two tries at that flow.</summary>
    public TimeSpan BoardLongestWait { get; init; } = TimeSpan.FromSeconds(4);

    /// <summary>No longer than four seconds, and never under the longest first wait.</summary>
    public static AllowedRange<TimeSpan> BoardLongestWaitRange { get; } =
        new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(4));

    /// <summary>How often a state's failed work is tried again, after the first time.</summary>
    public int WorkTriesAgain { get; init; } = 3;

    /// <summary>Never fewer than three, so work that fails in passing gets three more tries at least.</summary>
    public static AllowedRange<int> WorkTriesAgainRange { get; } = new(3, 6);

    /// <summary>
    /// How often it asks whether a failed camera is due a trial picture. The trial itself still waits for the camera's
    /// rest.
    /// </summary>
    public TimeSpan CameraLookPeriod { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>No longer than a second, so a camera due a trial waits at most that long for it to be seen.</summary>
    public static AllowedRange<TimeSpan> CameraLookPeriodRange { get; } =
        new(TimeSpan.FromSeconds(0.25), TimeSpan.FromSeconds(1));

    /// <summary>How long the program's end waits for the board's pins to be let go.</summary>
    public TimeSpan LongestPinRelease { get; init; } = GpioLines.DefaultLongestRelease;

    /// <summary>
    /// Never shorter than the drivers' own wait, which a healthy letting go may need, of the motors' switch too.
    /// </summary>
    public static AllowedRange<TimeSpan> LongestPinReleaseRange { get; } =
        new(GpioLines.DefaultLongestRelease, TimeSpan.FromSeconds(5));

    /// <summary>
    /// Adds these settings to a program, bound from their section strictly: a key under it that no setting has stops
    /// the start.
    /// </summary>
    public static OptionsBuilder<RetriesOptions> AddTo(IServiceCollection services) =>
        services.AddOptions<RetriesOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true);

    /// <summary>The key that sets this setting, such as Retries:WorkTriesAgain.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}

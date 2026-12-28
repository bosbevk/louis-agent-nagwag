using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Devices.Drivers.Presence.Hardware;

namespace Nagwag.Devices.Service.Presence.Driver;

/// <summary>
/// How the presence sensors' driver reads its wires, opens the radar's lost link again and gives a faulty heat sensor
/// up, from the device's settings, each as the driver's own limits have it unless set.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record PresenceSensorsOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "PresenceSensors";

    /// <summary>How often the driver looks at both sensors' wires.</summary>
    public TimeSpan LinesPeriod { get; init; } = PresenceLimits.Provisional.LinesPeriod;

    /// <summary>
    /// That often and no other for now: slower, a short movement falls between two looks, and faster, more looks fail
    /// on a poor wire, and each failed one leaves its sensor out for a while.
    /// </summary>
    public static AllowedRange<TimeSpan> LinesPeriodRange { get; } = OnlyThe(PresenceLimits.Provisional.LinesPeriod);

    /// <summary>How long the radar's link may bring nothing before it is closed and opened afresh.</summary>
    public TimeSpan LinkSilenceBound { get; init; } = PresenceLimits.Provisional.LinkSilenceBound;

    /// <summary>
    /// That long and no other for now: shorter, a radar that is quiet for a while is more often caught between two
    /// links as it speaks again.
    /// </summary>
    public static AllowedRange<TimeSpan> LinkSilenceBoundRange { get; } =
        OnlyThe(PresenceLimits.Provisional.LinkSilenceBound);

    /// <summary>How many faults of the heat sensor within the window lock it out.</summary>
    public int FaultsToLatch { get; init; } = PresenceLimits.Provisional.FaultsToLatch;

    /// <summary>
    /// That many and no other for now: with more, a sensor that sticks goes on saying somebody is there, and hides
    /// whoever really comes.
    /// </summary>
    public static AllowedRange<int> FaultsToLatchRange { get; } = OnlyThe(PresenceLimits.Provisional.FaultsToLatch);

    /// <summary>The window those faults are counted in.</summary>
    public TimeSpan FaultWindow { get; init; } = PresenceLimits.Provisional.FaultWindow;

    /// <summary>
    /// That long and no other for now: shorter, a sensor that sticks now and then is given up later or never, and
    /// hides people as well.
    /// </summary>
    public static AllowedRange<TimeSpan> FaultWindowRange { get; } = OnlyThe(PresenceLimits.Provisional.FaultWindow);

    /// <summary>How long the driver waits before it first opens the radar's lost link again.</summary>
    public TimeSpan ReopenFirstDelay { get; init; } = PresenceLimits.Provisional.ReopenFirstDelay;

    /// <summary>
    /// That long and no other for now: each wait is twice the one before, so a shorter first one can make a later one
    /// miss a radar that is back.
    /// </summary>
    public static AllowedRange<TimeSpan> ReopenFirstDelayRange { get; } =
        OnlyThe(PresenceLimits.Provisional.ReopenFirstDelay);

    /// <summary>The longest the driver waits between two tries at the radar's link.</summary>
    public TimeSpan ReopenMaxDelay { get; init; } = PresenceLimits.Provisional.ReopenMaxDelay;

    /// <summary>
    /// That long and no other for now: shorter helps a radar that works alone, but costs a few events beside a heat
    /// sensor that sticks, and writes a line for each try at a dead port.
    /// </summary>
    public static AllowedRange<TimeSpan> ReopenMaxDelayRange { get; } =
        OnlyThe(PresenceLimits.Provisional.ReopenMaxDelay);

    /// <summary>The least time between two log lines that say the same wire couldn't be read.</summary>
    public TimeSpan UnreadableNoteGap { get; init; } = PresenceLimits.Provisional.UnreadableNoteGap;

    /// <summary>
    /// How long that may be: ten seconds still keeps a wire that fails every other look from filling the log.
    /// </summary>
    public static AllowedRange<TimeSpan> UnreadableNoteGapRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromHours(1));

    /// <summary>
    /// The driver's limits with these numbers in them. A method, so the strict binding never takes it for a key.
    /// </summary>
    public PresenceLimits ToLimits() =>
        PresenceLimits.Create(linesPeriod: LinesPeriod, linkSilenceBound: LinkSilenceBound,
            faultsToLatch: FaultsToLatch, faultWindow: FaultWindow, reopenFirstDelay: ReopenFirstDelay,
            reopenMaxDelay: ReopenMaxDelay, unreadableNoteGap: UnreadableNoteGap);

    /// <summary>
    /// Adds these settings to a program, bound from their section strictly: a key under it that no setting has stops
    /// the start.
    /// </summary>
    public static OptionsBuilder<PresenceSensorsOptions> AddTo(IServiceCollection services) =>
        services.AddOptions<PresenceSensorsOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true);

    /// <summary>The key that sets this setting, such as PresenceSensors:UnreadableNoteGap.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";

    /// <summary>A range that holds this one value.</summary>
    private static AllowedRange<T> OnlyThe<T>(T value)
        where T : IComparable<T> => new(value, value);
}

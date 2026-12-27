using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Devices.Service.Control;

/// <summary>
/// The numbers the camera's controller runs by, from its settings. They are reasoned first numbers, not measured
/// ones: the bench measures them against real people at a gate.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record ControllerOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Controller";

    // How many sample periods may pass between two readings, one missed sample allowed, before the time between them
    // counts as unknown.
    private const int SamplesAGapMaySpan = 2;

    /// <summary>
    /// How long nobody may be sensed before presence counts as gone, and nobody within the interaction distance before
    /// a visitor counts as left.
    /// </summary>
    public TimeSpan CorroborationWindow { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// That time and no other for now: shorter, the camera would let people go sooner, and longer, it would notice
    /// fewer.
    /// </summary>
    public static AllowedRange<TimeSpan> CorroborationWindowRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));

    /// <summary>
    /// How long after somebody was last written down whoever comes may be a new visit, though nobody could be said to
    /// be gone, as with the radar out.
    /// </summary>
    public TimeSpan NewVisitAfter { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>
    /// How long that may be: never more than two minutes, since longer would make the camera notice less.
    /// </summary>
    public static AllowedRange<TimeSpan> NewVisitAfterRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(2));

    /// <summary>How many samples in a row must fail before sampling is reported as failing.</summary>
    public int FailedReadsToTell { get; init; } = 3;

    /// <summary>
    /// How many that may be: never more than three, since with more the camera would say for longer that it is well.
    /// </summary>
    public static AllowedRange<int> FailedReadsToTellRange { get; } = new(1, 3);

    /// <summary>
    /// How long Recovery waits, by time alone, before the camera goes back to Watching. Someone sensed ends Recovery
    /// first, but a stretch when presence can't be read counts toward it like any other.
    /// </summary>
    public TimeSpan ClearPeriod { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How long that may be: never more than thirty seconds, since longer would keep the camera from watching.
    /// </summary>
    public static AllowedRange<TimeSpan> ClearPeriodRange { get; } =
        new(TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30));

    /// <summary>How near the radar must see someone, in metres, for them to be a visitor the camera talks to.</summary>
    public double InteractionDistanceMetres { get; init; } = 3.0;

    /// <summary>How often the radar and the heat sensor are read.</summary>
    public TimeSpan PresenceSamplePeriod { get; init; } = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// That often and no other for now: slower, the camera would miss short movements, and faster, it would take two
    /// people who come close together for one a little more often.
    /// </summary>
    // A visit is over once whole readings cover the corroboration window, and a period that doesn't divide it ends the
    // visit later. A faster one also makes the longest gap shorter than a slow read may take. Mend both before this
    // becomes a range.
    public static AllowedRange<TimeSpan> PresenceSamplePeriodRange { get; } =
        new(TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(500));

    /// <summary>
    /// The longest a reading of nobody may come after the one before and still count toward someone being gone: two
    /// sample periods. A longer gap is a stretch nobody looked, so the window starts again.
    /// </summary>
    public TimeSpan LongestReadingGap => PresenceSamplePeriod * SamplesAGapMaySpan;

    /// <summary>How far Watching's sweep turns the camera at each step, in degrees.</summary>
    public int SweepStepDegrees { get; init; } = 5;

    /// <summary>How long Watching's sweep rests at each step.</summary>
    public TimeSpan SweepDwell { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>How long Recovery holds its view before it turns the camera back home.</summary>
    public TimeSpan RecoveryObserveTime { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>
    /// How long that may be: never more than three seconds, since longer would keep the camera from its other views.
    /// </summary>
    public static AllowedRange<TimeSpan> RecoveryObserveTimeRange { get; } =
        new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3));

    /// <summary>The key that sets this setting, such as Controller:NewVisitAfter.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}

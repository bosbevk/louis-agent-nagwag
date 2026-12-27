using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Measuring;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Allowing;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;

namespace Nagwag.Devices.Drivers.Camera.Heat.Telling;

/// <summary>
/// What a person may be told of the camera's heat: the last number of each chip, whether the camera was seen off, and
/// the last stop. It only listens, so nothing here decides what the camera may do. It has no lock of its own.
/// </summary>
internal sealed class WarmthNotes(HeatLimits limits, TimeProvider clock)
{
    // The last number of each chip that such a chip can have, with when it was read, or none so far.
    private Reading? _pi;
    private Reading? _camera;

    // A read of the Pi's chip has come back, with a number or without.
    private bool _wasPiAsked;

    // Somebody has looked at the camera's power, whatever that look could read.
    private bool _hasLooked;

    // When the camera's switch was last read, or none so far.
    private TimeSpan? _switchReadAt;

    // That read saw the camera off, and no program of it has begun since.
    private bool _isSeenOff;

    // The watch couldn't start, so nobody will read anything until the device starts again.
    private bool _isUnwatched;

    private CameraStop? _lastStop;

    /// <summary>Hears of one read of the Pi's chip that began then, or that none came.</summary>
    public void HearThePi(TimeSpan at, double? celsius)
    {
        _wasPiAsked = true;
        _pi = KeepIfPossible(Thermometer.PiChip, at, celsius) ?? _pi;
    }

    /// <summary>Hears what the camera's chip said with a photo, a failed one too, or that it said nothing.</summary>
    public void HearTheCamera(TimeSpan at, double? celsius) =>
        _camera = KeepIfPossible(Thermometer.CameraChip, at, celsius) ?? _camera;

    /// <summary>Hears that a program of the camera is about to begin, which switches the camera on.</summary>
    public void HearAProgramBegin() => _isSeenOff = false;

    /// <summary>
    /// Hears of one look at the camera's power, and whether it saw the camera off. A look that a program came in
    /// between of saw nothing of that, and still shows that the switch can be read.
    /// </summary>
    public void HearALook(TimeSpan at, CameraPowerStatus power, bool isSeenOff)
    {
        _hasLooked = true;

        // One failed read loses nothing while the last good one still counts, as with the Pi's chip.
        if (power is not CameraPowerStatus.NotKnown) (_switchReadAt, _isSeenOff) = (at, isSeenOff);
    }

    /// <summary>Hears what the camera may do from now on, by which a stop begins or ends.</summary>
    public void HearTheStage(HeatStage? stage)
    {
        // From one reason to be stopped to the other it is one stop still, since there were no photos in between.
        bool isStopped = stage is HeatStage.Stopped or HeatStage.BothLost;
        bool wasStopped = _lastStop is { EndedAtUtc: null };
        if (isStopped == wasStopped) return;

        _lastStop = isStopped
            ? new CameraStop(clock.GetUtcNow(), EndedAtUtc: null)
            : _lastStop! with { EndedAtUtc = clock.GetUtcNow() };
    }

    /// <summary>Hears that nobody watches the heat, now or later, so no number is on its way.</summary>
    public void HearThatNobodyWatches() => _isUnwatched = true;

    /// <summary>
    /// All of it as it stands at this moment, beside what the camera may do and whether a program of it is there.
    /// </summary>
    public WarmthReply TellAt(TimeSpan now, HeatStage? stage, bool isProgramThere)
    {
        var answeredAt = clock.GetUtcNow();
        var pi = Tell(Thermometer.PiChip, _pi, limits.Pi, WhyThePiHasNone);
        var camera = Tell(Thermometer.CameraChip, _camera, limits.Camera, WhyTheCameraHasNone(now, isProgramThere));
        return new WarmthReply(answeredAt, [pi, camera], TellTheStage(stage, SeesTheCameraOffAt(now)));

        // A number is told with its own age, so a clock that was set meanwhile doesn't make it younger or older.
        TemperatureReply Tell(Thermometer of, Reading? last, ChipLimits held, MissingTemperature whyNone)
        {
            var told = new LimitsReply(held.Warm, held.Stop, held.Back);
            return last is { } read && !IsLate(now, read.At)
                ? new TemperatureReply(of, new MeasurementReply(true, read.Celsius), answeredAt - (now - read.At),
                    missing: null, told)
                : new TemperatureReply(of, new MeasurementReply(false, null), readAtUtc: null, whyNone, told);
        }
    }

    /// <summary>Why the Pi's chip has no number now, when it has none.</summary>
    private MissingTemperature WhyThePiHasNone =>
        _wasPiAsked || _isUnwatched ? MissingTemperature.Unreadable : MissingTemperature.NotReadYet;

    /// <summary>
    /// Why the camera's chip has no number now, when it has none. Only one that was seen off lately is said to rest.
    /// </summary>
    private MissingTemperature WhyTheCameraHasNone(TimeSpan now, bool isProgramThere)
    {
        if (_isUnwatched) return MissingTemperature.Unreadable;
        if (isProgramThere || !_hasLooked) return MissingTemperature.NotReadYet;

        return _isSeenOff && IsSwitchReadAt(now) ? MissingTemperature.Resting : MissingTemperature.Unreadable;
    }

    /// <summary>
    /// Whether anybody can see if the camera is off. Before the first look nothing says that they can't.
    /// </summary>
    private bool SeesTheCameraOffAt(TimeSpan now) => !_isUnwatched && (!_hasLooked || IsSwitchReadAt(now));

    /// <summary>Whether the camera's switch was read lately enough to say anything of now.</summary>
    private bool IsSwitchReadAt(TimeSpan now) => _switchReadAt is { } at && !IsLate(now, at);

    /// <summary>What the camera may do, by the one table that decides it, and the last stop beside it.</summary>
    private CameraHeatReply TellTheStage(HeatStage? stage, bool seesTheCameraOff)
    {
        var allowed = HeatAllowance.ForStage(stage);
        var told = allowed switch
        {
            { MayStayOpen: true } => WarmthStage.Normal,
            { MayTakeStills: true } => WarmthStage.Slowed,
            _ => WarmthStage.Stopped
        };
        return new CameraHeatReply(told, allowed.Health.Reason, _lastStop, seesTheCameraOff);
    }

    /// <summary>Whether what was read then is too old to say anything of now, by the Pi's own bound.</summary>
    private static bool IsLate(TimeSpan now, TimeSpan at) => now - at > PiTemperatureLimits.LongestAge;

    /// <summary>What a chip has just said, or none when it said nothing or what no such chip can have.</summary>
    private static Reading? KeepIfPossible(Thermometer of, TimeSpan at, double? celsius) =>
        celsius is { } given && ThermometerRange.Includes(of, given) ? new Reading(given, at) : null;

    /// <summary>One number of a chip, and when it was read.</summary>
    private sealed record Reading(double Celsius, TimeSpan At);
}

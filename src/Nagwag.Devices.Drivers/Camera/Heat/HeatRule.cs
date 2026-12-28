using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;

namespace Nagwag.Devices.Drivers.Camera.Heat;

/// <summary>
/// Decides from the temperatures it is handed how much the camera may do: the worse of the two chips counts, and a
/// number that is missing, or that no such chip can have, never counts as cool. It has no lock of its own, so it is
/// asked by one at a time, and in the order things happen.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
internal sealed class HeatRule(HeatLimits limits)
{
    // It has no clock. Whoever asks says when, as the time that has passed since any one moment.

    private readonly CoolSpell _piCool = new(limits.Pi.Back);
    private readonly CoolSpell _cameraCool = new(limits.Camera.Back);
    private readonly CameraRest _rest = new();

    // The worst either chip has said since both were last cool for long enough.
    private HeatStage _worst = HeatStage.Normal;

    // When the read of the Pi's last good number began, or none while its chip can't be read.
    private TimeSpan? _piReadAt;

    // The Pi's chip couldn't be read for a while. It may have been too warm then, so it goes the way back from there.
    private bool _isPiDoubted;

    // The last photo came without a number, which a camera that was never asked doesn't.
    private bool _isPhotoWithoutNumber;

    // How many photos in a row have failed without a number, each with the camera on.
    private int _silentFailures;

    // When both were found to be lost, or none while the camera isn't stopped for that. That one of them can be read
    // again doesn't end it.
    private TimeSpan? _bothLostAt;

    // The camera had rested long enough as its program began, and hasn't given a number since.
    private bool _isRested;

    // When one of the two was read too hot, or none while the camera isn't stopped for that.
    private TimeSpan? _tooHotAt;

    // The cooling photo was due as the camera's last program began, so that program is it.
    private bool _isCoolingPhoto;

    /// <summary>
    /// What the camera may do now, or none while one of the two can't be read, or the Pi's chip was lost and isn't
    /// trusted yet, and nothing was too warm.
    /// </summary>
    public HeatStage? Stage => _worst switch
    {
        HeatStage.Stopped => HeatStage.Stopped,
        _ when _bothLostAt is not null => HeatStage.BothLost,
        HeatStage.Normal when _isPiDoubted || _piReadAt is null || _isPhotoWithoutNumber => null,
        _ => _worst
    };

    /// <summary>
    /// Takes one more reading of the Pi's chip, as old as the start of its read, or none, and says what the camera may
    /// do.
    /// </summary>
    public HeatStage? JudgePi(TimeSpan readBeganAt, double? celsius)
    {
        LoseAnOldReading(readBeganAt);
        if (celsius is not { } given || !ThermometerRange.Includes(Thermometer.PiChip, given))
        {
            // One read that fails loses nothing while the last good number still counts. At a start there is none.
            _isPiDoubted |= _piReadAt is null;
            return Stage;
        }

        _piReadAt = readBeganAt;
        _piCool.Take(readBeganAt, given);
        return Judge(readBeganAt, StageOf(given, limits.Pi));
    }

    /// <summary>
    /// Takes what the camera's chip said with a photo, or none once its number counts as missing: at once for a photo
    /// that came alone, after 5 seconds for an open camera. Whoever hands it in knows which. Says what the camera may
    /// do.
    /// </summary>
    public HeatStage? JudgeCamera(TimeSpan at, double? celsius)
    {
        LoseAnOldReading(at);
        _rest.End();

        // It came, so its number, or that there is none, is judged by itself from here on.
        _silentFailures = 0;

        // The cooling photo begins the camera's cool time anew, so what it was before the stop shortens nothing.
        if (_isCoolingPhoto) _cameraCool.End();

        _isPhotoWithoutNumber = celsius is not { } said || !ThermometerRange.Includes(Thermometer.CameraChip, said);
        if (_isPhotoWithoutNumber || celsius is not { } given)
        {
            if (_piReadAt is null) _bothLostAt ??= at;
            _cameraCool.AskAgain();

            // The number is still missing, so the camera is never normal by this, and too warm if it was that before.
            EndTheStopByItsPhoto(_worst);
            return Stage;
        }

        _cameraCool.Take(at, given, _isRested);
        _isRested = false;

        EndTheStopByItsPhoto(HeatStage.Warm);
        return Judge(at, StageOf(given, limits.Camera));
    }

    /// <summary>
    /// Takes what the camera's chip had said with a photo that failed, or none, and whether its program had the camera
    /// at all, and says what the camera may do. It never makes that more: a cool number ends no stop, and one that is
    /// missing is only counted.
    /// </summary>
    public HeatStage? JudgeFailedPhoto(TimeSpan at, double? celsius, bool hadTheCamera)
    {
        LoseAnOldReading(at);
        if (celsius is not { } given || !ThermometerRange.Includes(Thermometer.CameraChip, given))
        {
            // A program that never had the camera warmed nothing.
            if (hadTheCamera) _silentFailures++;
            return Stage;
        }

        _silentFailures = 0;
        if (given < limits.Camera.Back) return Stage;

        // It wasn't cool enough, so its cool time begins anew. A photo that failed never ends a stop.
        _cameraCool.End();
        return Judge(at, StageOf(given, limits.Camera));
    }

    /// <summary>
    /// Whether a stopped camera may take its one photo now, the cooling photo, to read how warm it is: it has rested
    /// for long enough since, and the Pi's chip is known to be cool, for a while already when neither could be read.
    /// </summary>
    public bool IsCoolingPhotoDueAt(TimeSpan now)
    {
        LoseAnOldReading(now);

        // The rest counts from the stop too, or a camera that was off long before it would be asked at once. Of two
        // reasons to be stopped, having been read too hot counts.
        return now - (_tooHotAt ?? _bothLostAt) >= HeatLimits.RestAfterStop &&
               _rest.LengthAt(now) >= HeatLimits.RestAfterStop && IsThePiCoolEnough;
    }

    /// <summary>
    /// Whether nothing says how warm the next try would make a camera that only fails: the Pi's chip can't be read, and
    /// too many photos in a row have failed without a number.
    /// </summary>
    public bool IsBlindAt(TimeSpan now)
    {
        LoseAnOldReading(now);
        return _piReadAt is null && _silentFailures >= HeatLimits.MostSilentFailures;
    }

    /// <summary>Says what the camera may do now, when the Pi's last number may have got too old.</summary>
    public HeatStage? JudgeAt(TimeSpan now)
    {
        LoseAnOldReading(now);
        return Stage;
    }

    /// <summary>
    /// Hears that a program of the camera is about to begin, for a photo or to stay open. Its rest ends here, and the
    /// first number after a long one is worth more. After a stop that number ends the stop alone, and the time a camera
    /// must be cool is still to come.
    /// </summary>
    public void WakeCamera(TimeSpan at)
    {
        _isCoolingPhoto = IsCoolingPhotoDueAt(at);
        _isRested = !_isCoolingPhoto && _rest.LengthAt(at) >= HeatLimits.CoolingTime;
        _rest.End();
    }

    /// <summary>Takes one look at whether the camera is off, by its power and by whether its program is gone.</summary>
    public void TakeLook(TimeSpan at, CameraPowerStatus power, bool isProgramGone)
    {
        _rest.TakeLook(at, power, isProgramGone);

        // Without a program it says nothing new, and it may have warmed up since, from its own power or from what is
        // around it. So what it said before says nothing of it now, whatever its power.
        if (isProgramGone) _cameraCool.AskAgain();
    }

    /// <summary>How long the camera has rested by now, or none while it doesn't, or nobody can tell.</summary>
    public TimeSpan? RestAt(TimeSpan now) => _rest.LengthAt(now);

    /// <summary>Forgets the Pi's last number once it is too old to say anything of now.</summary>
    private void LoseAnOldReading(TimeSpan now)
    {
        if (now - _piReadAt is not { } age || age <= PiTemperatureLimits.LongestAge) return;

        (_piReadAt, _isPiDoubted) = (null, true);
        if (_isPhotoWithoutNumber) _bothLostAt ??= now;
        _piCool.End();
    }

    /// <summary>
    /// Whether the Pi's half of the way out of a stop is done. After both were lost it must have been cool for a while,
    /// since nobody saw what it did meanwhile.
    /// </summary>
    private bool IsThePiCoolEnough => _tooHotAt is null ? _piCool.HasLasted : _piCool.IsCool;

    /// <summary>Puts what a chip has just said beside the worst so far, which only two cool chips end.</summary>
    private HeatStage? Judge(TimeSpan at, HeatStage said)
    {
        Worsen(said);

        // A photo that is under way as one of the two is read too hot began before that, so it can't end this stop.
        if (said is HeatStage.Stopped) (_tooHotAt, _isCoolingPhoto) = (_tooHotAt ?? at, false);

        // Too warm ends lower than it began, or the camera would open and close again and again at one limit. A chip
        // that was lost is trusted again by the same way back. Cool chips alone don't end a stop.
        if (_worst is not HeatStage.Stopped && _piCool.HasLasted && _cameraCool.HasLasted)
            (_worst, _isPiDoubted) = (HeatStage.Normal, false);

        return Stage;
    }

    /// <summary>
    /// Ends a stop when the photo that has come is the cooling photo, with this as the worst from then on. A camera
    /// that was read too hot must have said that it is cool. One nobody could read has done enough by taking it.
    /// </summary>
    private void EndTheStopByItsPhoto(HeatStage then)
    {
        // Asked again now, since the Pi may have got warm or fallen silent while the photo was taken.
        bool isTheCameraCoolEnough = _tooHotAt is null || _cameraCool.IsCool;
        if (_isCoolingPhoto && IsThePiCoolEnough && isTheCameraCoolEnough)
            (_worst, _tooHotAt, _bothLostAt) = (then, null, null);
    }

    /// <summary>Keeps the worse of what it was and this.</summary>
    private void Worsen(HeatStage stage) => _worst = stage > _worst ? stage : _worst;

    /// <summary>How bad this number is by its own chip's limits.</summary>
    private static HeatStage StageOf(double celsius, ChipLimits limits) => celsius switch
    {
        _ when celsius >= limits.Stop => HeatStage.Stopped,
        _ when celsius >= limits.Warm => HeatStage.Warm,
        _ => HeatStage.Normal
    };
}

using Nagwag.Packs.Watch.Noticing.State;

namespace Nagwag.Packs.Watch.Noticing;

/// <summary>One sensor's last reading and last yes, whatever the other one says, and its silence.</summary>
internal sealed class SensorWatch(NoticingSensors sensor, ListeningLimits limits, SensorWatch.Moment start)
{
    // The last reading, and the last sign of the Eye, which a refusal is too. Until there is one, it is the start.
    private Moment _read = start;
    private Moment _heard = start;
    private Moment? _lastYes;
    private bool _saysYes;
    private bool _toldSilence;
    private bool _isArmed = true;
    private bool _wasRead;

    /// <summary>When this sensor last gave a reading, or the start if it has given none.</summary>
    public Moment LastRead => _read;

    /// <summary>What this sensor says at this moment: out while it gives no reading to go by.</summary>
    public SensorsNow SaysNow(Moment now)
    {
        if (!_wasRead || now.TimeSince(_read) >= limits.Silence) return SensorsNow.Out;

        var holds = sensor is NoticingSensors.Radar ? limits.RadarQuiet : limits.MotionQuiet;
        return _lastYes is { } yes && now.TimeSince(yes) < holds ? SensorsNow.Notices : SensorsNow.Nothing;
    }

    /// <summary>Whether it gave a reading so lately that nothing is missing since.</summary>
    public bool IsHeard(Moment now) => _wasRead && now.TimeSince(_read) <= limits.Gap;

    /// <summary>A refusal: the Eye is there, but nothing is known of its sensor.</summary>
    public void HearTheEye(Moment now) => _heard = now;

    /// <summary>Takes its half of an answer: a reading ends a gap and a silence, and may be a new yes.</summary>
    public Reading Read(bool? half, Moment now)
    {
        if (half is not { } saysYes) return default;

        var without = now.TimeSince(_read);
        var gap = without > limits.Gap ? new Notice.Gap(_read.Time, now.Time, sensor) : null;
        var heardAgain = _toldSilence ? new Notice.HeardAgain(now.Time, sensor) : null;

        // After so long nobody knows what happened in between, so nothing from before counts.
        if (without >= limits.Silence) (_saysYes, _lastYes) = (false, null);
        var isNew = saysYes && !_saysYes && !IsTooSoon(now);
        var isFromTheStart = isNew && !_wasRead;

        _read = _heard = now;
        _saysYes = saysYes;
        if (saysYes) _lastYes = now;
        _toldSilence = false;
        _isArmed = true;
        _wasRead = true;
        return new Reading(gap, heardAgain, isNew ? sensor : NoticingSensors.None)
        {
            FromTheStartBy = isFromTheStart ? sensor : NoticingSensors.None
        };
    }

    /// <summary>The next reading must say the sensor is heard again, however late it comes.</summary>
    public void MarkTold()
    {
        _toldSilence = true;
        _isArmed = false;
    }

    /// <summary>When the Eye comes back, give the sensor a fresh wait for a reading.</summary>
    public void ListenAfresh(Moment now)
    {
        _heard = now;
        _isArmed = true;
    }

    /// <summary>How long until its silence has to be told, never below zero; none once it has been told.</summary>
    public TimeSpan? FindTimeLeft(Moment now)
    {
        if (!_isArmed) return null;

        var left = limits.Silence - now.TimeSince(_heard);
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>
    /// Whether a yes now still belongs to the one before. The radar says no now and then to what is still there.
    /// </summary>
    private bool IsTooSoon(Moment now) =>
        sensor is NoticingSensors.Radar && _lastYes is { } yes && now.TimeSince(yes) < limits.RadarQuiet;

    /// <summary>
    /// One moment: its time in UTC, to tell a person, and the steady clock's, to measure from. The computer may set the
    /// first one right at any time.
    /// </summary>
    internal readonly record struct Moment(DateTimeOffset Time, TimeSpan Steady)
    {
        /// <summary>How long ago the earlier moment was.</summary>
        public TimeSpan TimeSince(Moment earlier) => Steady - earlier.Steady;
    }

    /// <summary>What one reading of one sensor is worth. With no reading there is nothing in it.</summary>
    internal readonly record struct Reading(Notice? Gap, Notice? HeardAgain, NoticingSensors NewYesBy)
    {
        /// <summary>The sensor whose new yes is its very first reading.</summary>
        public NoticingSensors FromTheStartBy { get; init; }
    }
}

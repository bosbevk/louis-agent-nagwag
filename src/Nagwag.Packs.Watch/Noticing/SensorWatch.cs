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

    /// <summary>Whether there was ever a reading of it.</summary>
    public bool WasRead { get; private set; }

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

        _read = _heard = now;
        WasRead = true;
        _saysYes = saysYes;
        if (saysYes) _lastYes = now;
        _toldSilence = false;
        return new Reading(gap, heardAgain, isNew ? sensor : NoticingSensors.None);
    }

    /// <summary>Tells that it can't be heard, once, when that has lasted long enough by now.</summary>
    public Notice? TellSilence(Moment now)
    {
        if (FindTimeLeft(now) != TimeSpan.Zero) return null;

        _toldSilence = true;
        return new Notice.CantHear(_read.Time, sensor);
    }

    /// <summary>How long until its silence has to be told, never below zero; none once it has been told.</summary>
    public TimeSpan? FindTimeLeft(Moment now)
    {
        if (_toldSilence) return null;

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
    internal readonly record struct Reading(Notice? Gap, Notice? HeardAgain, NoticingSensors NewYesBy);
}

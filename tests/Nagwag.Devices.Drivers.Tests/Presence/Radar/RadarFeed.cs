using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Presence.Radar;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Drivers.Tests.Presence.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Presence.Radar;

/// <summary>
/// The radar's frames and line on a fake clock: each is given at a time from the start, and every change the
/// watch gave is kept in order.
/// </summary>
internal sealed class RadarFeed
{
    private static readonly TimeSpan FrameGap = TimeSpan.FromMilliseconds(100);
    private readonly FakeTimeProvider _time = new();
    private readonly long _start;
    private readonly PresenceLimits _limits;
    private readonly RadarWatch _watch;
    private readonly List<PresenceCause> _noted = [];

    /// <summary>A radar watched under these limits, its clock at the start.</summary>
    public RadarFeed(PresenceLimits limits)
    {
        _start = _time.GetTimestamp();
        _limits = limits;
        _watch = new RadarWatch(limits, _time);
    }

    /// <summary>Every change the watch gave so far.</summary>
    public IReadOnlyList<PresenceCause> Noted => _noted;

    /// <summary>One checked frame at that time, nobody there unless a state and a distance are given.</summary>
    public void Frame(TimeSpan at, RadarTargetState state = RadarTargetState.None, int centimetres = 0)
    {
        var report = new RadarReport(state, centimetres, 50, centimetres, 50, centimetres);
        _noted.AddRange(_watch.ObserveFrame(report, MoveTo(at)));
    }

    /// <summary>A frame with nobody there at each of those times.</summary>
    public void Frames(params TimeSpan[] times)
    {
        foreach (var at in times)
            Frame(at);
    }

    /// <summary>Just enough good frames to bring it up, a tenth of a second apart, ending at that time.</summary>
    public void Up(TimeSpan at)
    {
        for (var left = _limits.GoodFramesToRecover - 1; left >= 0; left--)
            Frame(at - FrameGap * left);
    }

    /// <summary>That many frames refused at that time.</summary>
    public void Refused(int count, TimeSpan at) => _noted.AddRange(_watch.ObserveRefused(count, MoveTo(at)));

    /// <summary>A read of the radar's line that begins at that time, with no answer yet.</summary>
    public void OutAsked(TimeSpan at) => _watch.BeginOutRead(MoveTo(at));

    /// <summary>One read of the radar's line at that time.</summary>
    public void Out(bool high, TimeSpan at) => _noted.AddRange(_watch.ObserveOut(high, MoveTo(at)));

    /// <summary>A read of the radar's line at that time that failed.</summary>
    public void OutUnreadable(TimeSpan at) => _noted.AddRange(_watch.ObserveOutUnreadable(MoveTo(at)));

    /// <summary>The radar's serial link lost at that time.</summary>
    public void LinkLost(TimeSpan at) => _noted.AddRange(_watch.ObserveLinkLost(MoveTo(at)));

    /// <summary>The health a check answers at that time.</summary>
    public PartHealth Report(TimeSpan at) => _watch.Report(MoveTo(at));

    /// <summary>The health at that time, without it counting as shown.</summary>
    public PartHealth HealthAt(TimeSpan at) => _watch.HealthAt(MoveTo(at));

    /// <summary>Whether the radar says someone is there at that time.</summary>
    public RadarReading Reading(TimeSpan at) => _watch.Reading(MoveTo(at));

    /// <summary>Moves the clock to that time from the start, and gives its timestamp.</summary>
    private long MoveTo(TimeSpan at)
    {
        _time.Advance(at - _time.GetElapsedTime(_start));
        return _time.GetTimestamp();
    }

    /// <summary>Limits that hold together, with three good frames to recover and five refused to fault.</summary>
    internal static PresenceLimits Limits(TimeSpan? staleAge = null, int refusedRunToFault = 5,
        int goodFramesToRecover = 3, TimeSpan? crossCheckBound = null) =>
        SampleLimits.Limits(staleAge: staleAge, refusedRunToFault: refusedRunToFault,
            goodFramesToRecover: goodFramesToRecover, crossCheckBound: crossCheckBound ?? S(2), noOneDuration: S(1));

    /// <summary>A span of seconds.</summary>
    internal static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);
}

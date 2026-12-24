using LouisAgent.Choices;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.HeatSensor;
using Nagwag.Devices.Drivers.Presence.Notes;

namespace Nagwag.Devices.Drivers.Tests.Presence.HeatSensor;

/// <summary>
/// A heat sensor whose line sticks high past its bound is a fault, which clears only once a check has shown it and
/// the line has read low for the hold, and enough faults inside the window lock the sensor out for good.
/// </summary>
public sealed class HeatSensorWatchTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly TimeSpan Window = TimeSpan.FromHours(24);
    private static readonly TimeSpan StaleAge = TimeSpan.FromSeconds(2);
    private static readonly PartHealth Ok = PartHealth.Ok(DevicePart.HeatSensor);
    private static readonly PartHealth BadReadings = Unavailable(PartReason.BadReadings);
    private static readonly PartHealth NoResponse = Unavailable(PartReason.NoResponse);
    private static readonly PartHealth Lockout = Unavailable(PartReason.ProtectionLockout);

    /// <summary>A pulse that falls back low, with its low gap before the next, is a working sensor.</summary>
    [Test]
    public void APulseWithItsLowGap_StaysOk()
    {
        var line = new Line(Limits());

        line.Low(S(0));
        line.High(S(0.5));
        line.High(S(4));
        line.Low(S(4.5));
        line.Low(S(7));
        line.High(S(7.5));
        line.High(S(11));

        Assert.That((line.Noted, line.Report()), Is.EqualTo((Array.Empty<PresenceCause>(), Ok)));
    }

    /// <summary>A line high for longer than the bound since it was last read low is a fault.</summary>
    [Test]
    public void AHighPastTheBound_IsAFault()
    {
        var line = new Line(Limits());

        line.Low(S(0));
        line.High(S(0.5));
        line.High(S(10) + Tick);

        Assert.That((line.Noted, line.Report()),
            Is.EqualTo((new[] { PresenceCause.HeatSensorStuckHigh }, BadReadings)));
    }

    /// <summary>A line high for exactly the bound is not yet stuck.</summary>
    [Test]
    public void AHighAtTheBound_StaysOk()
    {
        var line = new Line(Limits());

        line.Low(S(0));
        line.High(S(0.5));
        line.High(S(10));

        Assert.That((line.Noted, line.Report()), Is.EqualTo((Array.Empty<PresenceCause>(), Ok)));
    }

    /// <summary>Once shown, a fault clears when the line has read low for the whole hold, not a tick sooner.</summary>
    [Test]
    public void LowsClearAShownFault_AfterTheHold()
    {
        var line = new Line(Limits());
        line.Spell(S(10) + Tick);
        var shown = line.Report();

        line.Low(S(11));
        line.Low(S(41) - Tick);
        var beforeTheHold = line.Report();
        line.Low(S(41));

        Assert.That((line.Noted, shown, beforeTheHold, line.Report()),
            Is.EqualTo((new[] { PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered }, BadReadings,
                BadReadings, Ok)));
    }

    /// <summary>A fault no check has shown yet never clears, however long the line reads low.</summary>
    [Test]
    public void AFaultNoCheckHasShown_NeverClears()
    {
        var line = new Line(Limits());
        line.Spell(S(10) + Tick);

        line.Low(S(11));
        line.Low(S(100));
        var unshown = line.Noted.ToArray();
        var shown = line.Report();
        line.Low(S(100.5));

        Assert.That((unshown, shown, line.Noted),
            Is.EqualTo((new[] { PresenceCause.HeatSensorStuckHigh }, BadReadings,
                new[] { PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered })));
    }

    /// <summary>A fault a failed read hid from the check isn't shown, so it waits for a check that shows it.</summary>
    [Test]
    public void AFaultHiddenByAFailedRead_IsNotYetShown()
    {
        var line = new Line(Limits());
        line.Spell(S(10) + Tick);
        line.Unreadable(S(11));
        var hidden = line.Report();

        line.Low(S(12));
        line.Low(S(50));
        var unshown = line.Noted.ToArray();
        var shown = line.Report();
        line.Low(S(51));

        Assert.That((hidden, unshown, shown, line.Noted),
            Is.EqualTo((NoResponse, new[] { PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorLineUnreadable },
                BadReadings,
                new[]
                {
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorLineUnreadable,
                    PresenceCause.HeatSensorRecovered
                })));
    }

    /// <summary>A high inside the hold starts the hold again from the next low.</summary>
    [Test]
    public void AHighInsideTheHold_StartsItAgain()
    {
        var line = new Line(Limits());
        line.Spell(S(10) + Tick);
        line.Report();

        line.Low(S(11));
        line.High(S(31));
        line.Low(S(32));
        line.Low(S(62) - Tick);
        var beforeTheNewHold = line.Noted.ToArray();
        line.Low(S(62));

        Assert.That((beforeTheNewHold, line.Noted),
            Is.EqualTo((new[] { PresenceCause.HeatSensorStuckHigh },
                new[] { PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered })));
    }

    /// <summary>A fault and its clearing are each given once, however many reads follow them.</summary>
    [Test]
    public void EachChange_IsGivenOnce()
    {
        var line = new Line(Limits());

        line.Spell(S(10) + Tick);
        line.High(S(15));
        line.High(S(20));
        line.Report();
        line.Low(S(21));
        line.Low(S(51));
        line.Low(S(60));
        line.Low(S(90));

        Assert.That(line.Noted,
            Is.EqualTo(new[] { PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered }));
    }

    /// <summary>
    /// The third fault inside the window locks the sensor out, given once as the lockout, and nothing after clears
    /// it: not lows for an hour, not checks, not a failed read.
    /// </summary>
    [Test]
    public void ThreeFaultsInsideTheWindow_LockItOut_ForGood()
    {
        var line = new Line(Limits());
        line.FaultAndClear(S(20));
        line.FaultAndClear(S(100));
        line.Spell(S(200));
        var latched = line.Report();

        line.Low(S(201));
        line.Low(S(3800));
        var afterLows = line.Report();
        line.Unreadable(S(3801));

        Assert.That((line.Noted, latched, afterLows, line.Report()),
            Is.EqualTo((
                new[]
                {
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                    PresenceCause.HeatSensorLockedOut, PresenceCause.HeatSensorLineUnreadable
                }, Lockout, Lockout, Lockout)));
    }

    /// <summary>Faults a whole window apart never lock it out: one exactly a window old no longer counts.</summary>
    [Test]
    public void FaultsAWindowApart_DontLockItOut()
    {
        var line = new Line(Limits());

        line.FaultAndClear(S(20));
        line.FaultAndClear(S(20) + Window);
        line.Spell(S(20) + Window * 2);

        Assert.That((line.Noted, line.Report()),
            Is.EqualTo((
                new[]
                {
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                    PresenceCause.HeatSensorStuckHigh
                }, BadReadings)));
    }

    /// <summary>
    /// A line never read, or whose read failed, gives no response, and failed reads add no fault: their spell is only
    /// noted, once, its first read failed from the start too.
    /// </summary>
    [Test]
    public void AnUnreadableLine_GivesNoResponse_AndAddsNoFault()
    {
        var line = new Line(Limits());
        var neverRead = line.Report();

        line.Unreadable(S(1));
        line.Unreadable(S(3600));
        var unreadable = line.Report();
        line.Low(S(3601));

        Assert.That((line.Noted, neverRead, unreadable, line.Report()),
            Is.EqualTo((new[] { PresenceCause.HeatSensorLineUnreadable }, NoResponse, NoResponse, Ok)));
    }

    /// <summary>
    /// A spell of failed reads is noted once, on its first, and a good read then a new failure is a new spell.
    /// </summary>
    [Test]
    public void EachSpellTheLineCantBeRead_IsNotedOnce()
    {
        var line = new Line(Limits());
        line.Low(S(0));

        line.Unreadable(S(1));
        line.Unreadable(S(2));
        line.Unreadable(S(3));
        var afterThree = line.Noted.ToArray();
        line.Low(S(4));
        line.Unreadable(S(5));

        Assert.That((afterThree, line.Noted),
            Is.EqualTo((new[] { PresenceCause.HeatSensorLineUnreadable },
                new[] { PresenceCause.HeatSensorLineUnreadable, PresenceCause.HeatSensorLineUnreadable })));
    }

    /// <summary>A failed read ends what the watch knew of the line, so the bound runs again from the next.</summary>
    [Test]
    public void AFailedRead_StartsTheBoundAgain()
    {
        var line = new Line(Limits());

        line.Low(S(0));
        line.High(S(1));
        line.Unreadable(S(5));
        line.High(S(30));
        var afterTheGap = line.Noted.ToArray();
        line.High(S(40) + Tick);

        Assert.That((afterTheGap, line.Noted),
            Is.EqualTo((new[] { PresenceCause.HeatSensorLineUnreadable },
                new[] { PresenceCause.HeatSensorLineUnreadable, PresenceCause.HeatSensorStuckHigh })));
    }

    /// <summary>
    /// A line whose last read was good but that has not been read since for the stale age gives no response, a tick
    /// sooner it is still ok, and the next good read brings it back.
    /// </summary>
    [Test]
    public void ALineNotReadForTheStaleAge_GivesNoResponse_UntilItIsReadAgain()
    {
        var line = new Line(Limits());
        line.Low(S(0));

        var oneTickShort = line.ReportAt(StaleAge - Tick);
        var atTheAge = line.ReportAt(StaleAge);
        line.Low(StaleAge + S(0.5));

        Assert.That((oneTickShort, atTheAge, line.Report()), Is.EqualTo((Ok, NoResponse, Ok)));
    }

    /// <summary>A sensor locked out stays locked out however long its line goes unread.</summary>
    [Test]
    public void ALockedOutSensor_StaysLockedOut_PastTheStaleAge()
    {
        var line = new Line(Limits(faultsToLatch: 1));
        line.Spell(S(20));

        Assert.That(line.ReportAt(S(20) + StaleAge * 10), Is.EqualTo(Lockout));
    }

    /// <summary>
    /// The reading is nobody before any read, then someone while the line was last read high, kept through a failed
    /// read however long ago that high was, and nobody once it reads low.
    /// </summary>
    [Test]
    public void TheReading_FollowsTheLastLevelRead()
    {
        var line = new Line(Limits());
        var levels = new List<bool> { line.SeesSomeone };

        line.High(S(0));
        levels.Add(line.SeesSomeone);
        line.Unreadable(S(5));
        levels.Add(line.SeesSomeone);
        line.Low(S(6));
        levels.Add(line.SeesSomeone);

        Assert.That(levels, Is.EqualTo(new[] { false, true, true, false }));
    }

    /// <summary>The stuck bound is the one given: one line is stuck under a short bound, fine under a long.</summary>
    [Test]
    public void TheBound_ComesFromTheLimitsGiven() =>
        Assert.That(Both(Limits(), Limits(stuckHighBound: S(20)), line =>
            {
                line.Low(S(0));
                line.High(S(15));
            }),
            Is.EqualTo((new[] { PresenceCause.HeatSensorStuckHigh }, Array.Empty<PresenceCause>())));

    /// <summary>The clearing hold is the one given.</summary>
    [Test]
    public void TheHold_ComesFromTheLimitsGiven() =>
        Assert.That(Both(Limits(), Limits(clearingHold: S(60)), line =>
            {
                line.Spell(S(10) + Tick);
                line.Report();
                line.Low(S(11));
                line.Low(S(45));
            }),
            Is.EqualTo((new[] { PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered },
                new[] { PresenceCause.HeatSensorStuckHigh })));

    /// <summary>The count of faults that locks the sensor out is the one given.</summary>
    [Test]
    public void TheCount_ComesFromTheLimitsGiven() =>
        Assert.That(Both(Limits(), Limits(faultsToLatch: 2), line =>
            {
                line.FaultAndClear(S(20));
                line.Spell(S(100));
            }),
            Is.EqualTo((
                new[]
                {
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                    PresenceCause.HeatSensorStuckHigh
                },
                new[]
                {
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                    PresenceCause.HeatSensorLockedOut
                })));

    /// <summary>The window the faults count in is the one given.</summary>
    [Test]
    public void TheWindow_ComesFromTheLimitsGiven() =>
        Assert.That(Both(Limits(faultsToLatch: 2), Limits(faultsToLatch: 2, faultWindow: TimeSpan.FromHours(1)),
                line =>
                {
                    line.FaultAndClear(S(20));
                    line.Spell(S(20) + TimeSpan.FromHours(2));
                }),
            Is.EqualTo((
                new[]
                {
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                    PresenceCause.HeatSensorLockedOut
                },
                new[]
                {
                    PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                    PresenceCause.HeatSensorStuckHigh
                })));

    /// <summary>The heat sensor's changes are logged under names that say which part and what happened to it.</summary>
    [Test]
    public void TheChanges_AreNamedForTheHeatSensor() =>
        Assert.That(
            new[]
            {
                PresenceCause.HeatSensorStuckHigh, PresenceCause.HeatSensorRecovered,
                PresenceCause.HeatSensorLockedOut
            }.Select(c => c.Wire()),
            Is.EqualTo(new[] { "heat_sensor_stuck_high", "heat_sensor_recovered", "heat_sensor_locked_out" }));

    /// <summary>The same reads of the line under two limits, and what each watch gave.</summary>
    private static (PresenceCause[] First, PresenceCause[] Second) Both(PresenceLimits first, PresenceLimits second,
        Action<Line> reads)
    {
        var one = new Line(first);
        var other = new Line(second);
        reads(one);
        reads(other);
        return ([.. one.Noted], [.. other.Noted]);
    }

    /// <summary>Limits that hold together, with any number changed.</summary>
    private static PresenceLimits Limits(TimeSpan? stuckHighBound = null, TimeSpan? clearingHold = null,
        int faultsToLatch = 3, TimeSpan? faultWindow = null) =>
        new(TimeSpan.FromMilliseconds(500), stuckHighBound ?? S(10), clearingHold ?? S(30), faultsToLatch,
            faultWindow ?? Window, S(2), 5, 3, S(8), S(5), S(0.5), S(10), StaleAge, S(6), S(2));

    /// <summary>The heat sensor unavailable for that reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.HeatSensor, PartCondition.Unavailable, reason);

    /// <summary>A span of seconds.</summary>
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

    /// <summary>
    /// The heat sensor's line on a fake clock: each read is taken at a time from the start, and every change the
    /// watch gave is kept in order.
    /// </summary>
    private sealed class Line
    {
        private readonly FakeTimeProvider _time = new();
        private readonly long _start;
        private readonly PresenceLimits _limits;
        private readonly HeatSensorWatch _watch;
        private readonly List<PresenceCause> _noted = [];

        /// <summary>A line watched under these limits, its clock at the start.</summary>
        public Line(PresenceLimits limits)
        {
            _start = _time.GetTimestamp();
            _limits = limits;
            _watch = new HeatSensorWatch(limits, _time);
        }

        /// <summary>Whether the watch says someone is there now.</summary>
        public bool SeesSomeone => _watch.Reading(_time.GetTimestamp()).Detected;

        /// <summary>Every change the watch gave so far.</summary>
        public IReadOnlyList<PresenceCause> Noted => _noted;

        /// <summary>Reads the line low at that time.</summary>
        public void Low(TimeSpan at) => Read(false, at);

        /// <summary>Reads the line high at that time.</summary>
        public void High(TimeSpan at) => Read(true, at);

        /// <summary>A read at that time that failed.</summary>
        public void Unreadable(TimeSpan at)
        {
            MoveTo(at);
            _noted.AddRange(_watch.ObserveUnreadable());
        }

        /// <summary>The health a check answers now.</summary>
        public PartHealth Report() => _watch.Report(_time.GetTimestamp());

        /// <summary>The health a check answers at that time, with no read since the last.</summary>
        public PartHealth ReportAt(TimeSpan at)
        {
            MoveTo(at);
            return Report();
        }

        /// <summary>A stuck spell: low just over the bound before, then high at the onset.</summary>
        public void Spell(TimeSpan onset)
        {
            Low(onset - _limits.StuckHighBound - Tick);
            High(onset);
        }

        /// <summary>A stuck spell, shown by a check, then lows for the whole hold, which clear it.</summary>
        public void FaultAndClear(TimeSpan onset)
        {
            Spell(onset);
            Report();
            Low(onset + S(1));
            Low(onset + S(1) + _limits.ClearingHold);
        }

        /// <summary>Takes one read at that time, keeping what changed.</summary>
        private void Read(bool high, TimeSpan at)
        {
            MoveTo(at);
            _noted.AddRange(_watch.Observe(high, _time.GetTimestamp()));
        }

        /// <summary>Moves the clock to that time from the start.</summary>
        private void MoveTo(TimeSpan at) => _time.Advance(at - _time.GetElapsedTime(_start));
    }
}

using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Loop;

namespace Nagwag.Devices.Drivers.Tests.Motors.Loop;

/// <summary>
/// The head is steady only after enough readings that agree, for long enough, and it settles where the last of them
/// was.
/// </summary>
public sealed class SteadyRunTests
{
    private FakeTimeProvider _clock = null!;
    private SteadyRun _run = null!;

    /// <summary>A run with no reading yet: 0.2 s, three readings and one degree make it steady.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider();
        _run = new SteadyRun(HeadLimits.Provisional, _clock);
    }

    /// <summary>
    /// Readings that agree aren't steady until they have agreed for the whole time, however many they are.
    /// </summary>
    [Test]
    public void ReadingsThatAgreeForLessThanTheSteadyTime_AreNotSteady()
    {
        Count(10);
        CountAfter(100, 10);
        Assert.That(_run.Settled, Is.Null, "two readings");

        CountAfter(50, 10);
        CountAfter(49, 10);
        Assert.That(_run.Settled, Is.Null, "four readings in 199 ms");

        CountAfter(1, 10);
        Assert.That(_run.Settled, Is.EqualTo(new SteadyRun.Reading(10, 0)), "at the steady time");
    }

    /// <summary>
    /// Two readings aren't steady, however long apart. A gap over 250 ms also ends the run, and unsettles a head that
    /// had settled, since nobody saw what it did in between.
    /// </summary>
    [Test]
    public void ALongGapBetweenTwoReadings_IsNotSteady()
    {
        Count(10);
        CountAfter(250, 10);
        Assert.That(_run.Settled, Is.Null, "two readings");

        CountAfter(100, 10);
        Assert.That(_run.Settled, Is.EqualTo(new SteadyRun.Reading(10, 0)), "the third, after a gap just allowed");

        CountAfter(251, 10);
        Assert.That(_run.Settled, Is.Null, "after a gap too long");

        CountAfter(100, 10);
        Assert.That(_run.Settled, Is.Null, "the second of the new run");

        CountAfter(100, 10);
        Assert.That(_run.Settled, Is.EqualTo(new SteadyRun.Reading(10, 0)), "the third of the new run");
    }

    /// <summary>A reading that was refused starts the run over, and unsettles a head that had settled.</summary>
    [Test]
    public void ARefusedReading_StartsTheSteadyRunAgain()
    {
        Count(10);
        CountAfter(100, 10);
        _run.StartAgain();
        CountAfter(100, 10);
        Assert.That(_run.Settled, Is.Null, "the first after the refusal");

        CountAfter(100, 10);
        Assert.That(_run.Settled, Is.Null, "the second");

        CountAfter(100, 10);
        Assert.That(_run.Settled, Is.Not.Null, "the third");

        _run.StartAgain();
        Assert.That(_run.Settled, Is.Null, "refused once more");
    }

    /// <summary>
    /// The last two readings are kept through a restart, so a turn given up on just after a new pulse can still be
    /// judged by the reading from before it.
    /// </summary>
    [Test]
    public void TheLastTwoReadings_OutliveARestart()
    {
        Assert.That((_run.Before, _run.Latest), Is.EqualTo(((SteadyRun.Reading?)null, (SteadyRun.Reading?)null)));

        Count(10);
        CountAfter(50, 11);
        _run.StartAgain();
        Assert.That(_run.Before, Is.EqualTo(new SteadyRun.Reading(10, 0)));
        Assert.That(_run.Latest, Is.EqualTo(new SteadyRun.Reading(11, 0)));

        CountAfter(50, 25);
        Assert.That(_run.Before, Is.EqualTo(new SteadyRun.Reading(11, 0)), "across the restart");
        Assert.That(_run.Latest, Is.EqualTo(new SteadyRun.Reading(25, 0)), "across the restart");
    }

    /// <summary>The head settles at the last reading of its run, which is where the motors are now.</summary>
    [Test]
    public void TheSettledReading_IsTheLastOfTheRun()
    {
        Settle(34.0, 34.1, 34.6);

        Assert.That(_run.Settled, Is.EqualTo(new SteadyRun.Reading(34.6, 0)));
        Assert.That(_run.Settled!.ToAim(), Is.EqualTo(new AimAngles(35, 0)));
    }

    /// <summary>
    /// A head that has settled stays settled where it was while its readings agree. One that leaves the band begins a
    /// new run with that reading, which must grow steady itself.
    /// </summary>
    [Test]
    public void ARunThatStaysSteady_SettlesOnce()
    {
        Settle(34.0, 34.1, 34.6);
        CountAfter(50, 34.4);
        CountAfter(50, 34.6);
        CountAfter(50, 34.2);
        Assert.That(_run.Settled, Is.EqualTo(new SteadyRun.Reading(34.6, 0)), "inside the band");

        CountAfter(50, 36.0);
        Assert.That(_run.Settled, Is.Null, "out of the band");

        CountAfter(100, 36.1);
        CountAfter(100, 36.2);
        Assert.That(_run.Settled, Is.EqualTo(new SteadyRun.Reading(36.2, 0)), "the new run");
    }

    /// <summary>
    /// Either axis alone keeps the head from being steady. The whole band counts, from the lowest reading to the
    /// highest, so a head that creeps is never steady however close each reading is to the one before it.
    /// </summary>
    [TestCase(0.3, 0)]
    [TestCase(-0.3, 0)]
    [TestCase(0, 0.3)]
    public void AnAxisThatCreeps_KeepsTheHeadUnsteady(double panEachReading, double tiltEachReading)
    {
        // Each fifth reading comes just as the time is up, and is 1.2 degrees from the first.
        for (int reading = 0; reading <= 8; reading++)
        {
            _run.Count(new SteadyRun.Reading(panEachReading * reading, tiltEachReading * reading));
            Assert.That(_run.Settled, Is.Null, $"reading {reading}");
            _clock.Advance(TimeSpan.FromMilliseconds(50));
        }
    }

    /// <summary>An aim is the nearest whole degree, and a half goes away from home on either side.</summary>
    [Test]
    public void ToAim_RoundsAHalfAwayFromHome()
    {
        Assert.That(new SteadyRun.Reading(7.5, -4.5).ToAim(), Is.EqualTo(new AimAngles(8, -5)));
        Assert.That(new SteadyRun.Reading(-6.5, 3.49).ToAim(), Is.EqualTo(new AimAngles(-7, 3)));
    }

    /// <summary>Counts these pans a tenth of a second apart.</summary>
    private void Settle(double first, double second, double third)
    {
        Count(first);
        CountAfter(100, second);
        CountAfter(100, third);
    }

    /// <summary>Counts this pan after this many milliseconds, with the tilt at home.</summary>
    private void CountAfter(int milliseconds, double panDegrees)
    {
        _clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
        Count(panDegrees);
    }

    /// <summary>Counts this pan now, with the tilt at home.</summary>
    private void Count(double panDegrees) => _run.Count(new SteadyRun.Reading(panDegrees, 0));
}

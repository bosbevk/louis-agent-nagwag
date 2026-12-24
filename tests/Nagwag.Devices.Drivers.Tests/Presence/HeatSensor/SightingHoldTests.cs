using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence.HeatSensor;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Drivers.Tests.Presence.Hardware;

namespace Nagwag.Devices.Drivers.Tests.Presence.HeatSensor;

/// <summary>
/// The heat sensor goes on saying someone is there for a while after its line falls, and nothing else follows that
/// held sighting: a stuck line, its clearing and an unheard line are judged by the line's own levels.
/// </summary>
public sealed class SightingHoldTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);
    private static readonly TimeSpan StaleAge = TimeSpan.FromSeconds(2);
    private static readonly PartHealth Ok = PartHealth.Ok(DevicePart.HeatSensor);
    private static readonly PartHealth BadReadings = Unavailable(PartReason.BadReadings);
    private static readonly PartHealth NoResponse = Unavailable(PartReason.NoResponse);

    private FakeTimeProvider _time = null!;
    private long _start;

    /// <summary>A fresh clock for each test.</summary>
    [SetUp]
    public void MakeTheClock()
    {
        _time = new FakeTimeProvider();
        _start = _time.GetTimestamp();
    }

    /// <summary>A sighting outlasts its line's fall, and ends once the hold has passed since the last high.</summary>
    [Test]
    public void ASighting_IsHeldFromTheLastHighRead_AndEndsWithTheHold()
    {
        var watch = Watch(S(2));
        watch.Observe(true, At(S(0)));
        watch.Observe(true, At(S(0.4)));
        watch.Observe(false, At(S(0.5)));

        var levels = new[]
        {
            SeesSomeone(watch, S(0.5)), SeesSomeone(watch, S(2.4) - Tick), SeesSomeone(watch, S(2.4))
        };

        Assert.That(levels, Is.EqualTo(new[] { true, true, false }));
    }

    /// <summary>
    /// Highs with a lasting low between each never count as stuck, though the held sighting carries on across them for
    /// three times the stuck bound.
    /// </summary>
    [Test]
    public void HighsWithLastingLowsBetween_AreNeverStuck_ThoughTheSightingNeverEnds()
    {
        var watch = Watch(S(3));
        var noted = new List<PresenceCause>();
        var levels = new List<bool>();

        // Each pulse is high for 1.9 seconds, then low for 2.3, and ends with its last low read.
        for (var pulse = 0; pulse < 8; pulse++)
        {
            var from = S(4.2) * pulse;
            noted.AddRange(watch.Observe(true, At(from)));
            noted.AddRange(watch.Observe(true, At(from + S(1.8))));
            noted.AddRange(watch.Observe(false, At(from + S(1.9))));
            noted.AddRange(watch.Observe(false, At(from + S(4.1))));
            levels.Add(SeesSomeone(watch, from + S(4.1)));
        }

        Assert.Multiple(() =>
        {
            Assert.That(levels, Is.All.True);
            Assert.That((noted, watch.Report(_time.GetTimestamp())), Is.EqualTo((Array.Empty<PresenceCause>(), Ok)));
        });
    }

    /// <summary>
    /// A stuck line that falls is a fault still while its sighting is held, and its clearing counts from its first low
    /// read, not from the end of the held sighting.
    /// </summary>
    [Test]
    public void AStuckLinesClearing_CountsItsOwnLows_NotTheHeldSighting()
    {
        var watch = Watch(S(2));
        watch.Observe(false, At(S(0)));
        watch.Observe(true, At(S(10) + Tick));
        watch.Report(_time.GetTimestamp());

        watch.Observe(false, At(S(11)));
        var whileHeld = (SeesSomeone(watch, S(11)), watch.Report(_time.GetTimestamp()));
        foreach (var seconds in new[] { 11.5, 12, 12.5, 13 })
            watch.Observe(false, At(S(seconds)));
        var tooSoon = watch.Observe(false, At(S(41) - Tick));
        var onTime = watch.Observe(false, At(S(41)));

        Assert.That((whileHeld, tooSoon, onTime), Is.EqualTo((
            (true, BadReadings), Array.Empty<PresenceCause>(), new[] { PresenceCause.HeatSensorRecovered })));
    }

    /// <summary>
    /// A held sighting never makes the sensor heard: a line that can't be read, or isn't read for its stale age, gives
    /// no response while the sighting lasts.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public void AHeldSighting_NeverMakesTheSensorHeard(bool theReadFails)
    {
        var watch = Watch(S(5));
        watch.Observe(true, At(S(0)));
        watch.Observe(false, At(S(0.1)));
        var heard = watch.Report(At(S(0.2)));

        if (theReadFails) watch.ObserveUnreadable();
        var unheard = watch.Report(At(theReadFails ? S(0.3) : S(0.1) + StaleAge));
        var held = watch.Reading(_time.GetTimestamp()).Detected;

        Assert.That((heard, unheard, held), Is.EqualTo((Ok, NoResponse, true)));
    }

    /// <summary>A watch that calls a line stuck after ten seconds, and holds a sighting this long.</summary>
    private HeatSensorWatch Watch(TimeSpan sightingHold) =>
        new(SampleLimits.Limits(linesPeriod: S(0.1), sightingHold: sightingHold), _time);

    /// <summary>Whether the watch says someone is there at that time from the start.</summary>
    private bool SeesSomeone(HeatSensorWatch watch, TimeSpan at) => watch.Reading(At(at)).Detected;

    /// <summary>Moves the clock to that time from the start, and gives its timestamp.</summary>
    private long At(TimeSpan at)
    {
        _time.Advance(at - _time.GetElapsedTime(_start));
        return _time.GetTimestamp();
    }

    /// <summary>The heat sensor unavailable for that reason.</summary>
    private static PartHealth Unavailable(PartReason reason) =>
        new(DevicePart.HeatSensor, PartCondition.Unavailable, reason);

    /// <summary>A span of seconds.</summary>
    private static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);
}

using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat;

/// <summary>
/// The numbers the heat is held to, written out as digits this one time, so none of them changes unseen.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatLimitsTests
{
    private static readonly HeatLimits Limits = HeatLimits.Highest;

    /// <summary>The Pi's chip and the camera's each go back below where they are too warm, and stop above it.</summary>
    [Test]
    public void TheSixLimits_AreTheNumbersAgreed()
    {
        double[] pi = [Limits.Pi.Back, Limits.Pi.Warm, Limits.Pi.Stop];
        double[] camera = [Limits.Camera.Back, Limits.Camera.Warm, Limits.Camera.Stop];

        Assert.Multiple(() =>
        {
            Assert.That(pi, Is.EqualTo(new double[] { 65, 70, 75 }), "the Pi's");
            Assert.That(camera, Is.EqualTo(new double[] { 45, 48, 50 }), "the camera's");
        });
    }

    /// <summary>Too warm ends only after 2 minutes of being cool, or of rest.</summary>
    [Test]
    public void TheWayBack_TakesTwoMinutes() =>
        Assert.That(HeatLimits.CoolingTime, Is.EqualTo(TimeSpan.FromMinutes(2)));

    /// <summary>A camera that is slowed rests 10 seconds between two photos.</summary>
    [Test]
    public void ASlowedCamera_RestsTenSecondsBetweenTwoPhotos() =>
        Assert.That(HeatLimits.RestBetweenSlowedPhotos, Is.EqualTo(TimeSpan.FromSeconds(10)));

    /// <summary>A camera that was too hot rests 10 minutes before the photo that may end that.</summary>
    [Test]
    public void AStoppedCamera_RestsTenMinutes() =>
        Assert.That(HeatLimits.RestAfterStop, Is.EqualTo(TimeSpan.FromMinutes(10)));

    /// <summary>Two photos in a row may fail without a number beside a Pi that can't be read.</summary>
    [Test]
    public void ABrokenCamera_MayBeSilentTwice() => Assert.That(HeatLimits.MostSilentFailures, Is.EqualTo(2));

    /// <summary>The heat watch goes round every 10 seconds, and its stop waits 2 seconds for a round.</summary>
    [Test]
    public void TheWatch_GoesRoundEveryTenSeconds_AndStopsWithinTwo() =>
        Assert.That((HeatLimits.WatchPeriod, HeatLimits.WatchStopDeadline),
            Is.EqualTo((TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(2))));

    /// <summary>
    /// A start waits 2 seconds for the watch's first round, as long as the round's two reads may take side by side.
    /// </summary>
    [Test]
    public void AStart_WaitsTwoSecondsForTheFirstRound() =>
        Assert.That((HeatLimits.FirstRoundDeadline, PiTemperatureLimits.ReadDeadline, HeatLimits.PowerReadDeadline),
            Is.EqualTo((TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2))));

    /// <summary>The Pi's last number counts for three of the watch's rounds and one read, so two may fail.</summary>
    [Test]
    public void ThePisNumber_CountsForThreeRoundsAndOneRead() =>
        Assert.That(PiTemperatureLimits.LongestAge,
            Is.EqualTo(3 * HeatLimits.WatchPeriod + PiTemperatureLimits.ReadDeadline));

    /// <summary>
    /// A watch that is stuck counts as gone after the same 32 seconds, and an open camera asks for that every second.
    /// </summary>
    [Test]
    public void AStuckWatch_CountsAsGoneAfter32Seconds_AndAnOpenCameraAsksEverySecond() =>
        Assert.That((HeatLimits.LongestUnwatched, HeatLimits.OpenCameraCheckPeriod),
            Is.EqualTo((TimeSpan.FromSeconds(32), TimeSpan.FromSeconds(1))));

    /// <summary>
    /// The camera's chip can be anywhere from 1 °C to 127, both included. One that says it is colder or hotter than
    /// that has said nothing.
    /// </summary>
    [TestCase(-20, false)]
    [TestCase(0, false)]
    [TestCase(0.999, false)]
    [TestCase(1, true)]
    [TestCase(46, true)]
    [TestCase(80, true)]
    [TestCase(81, true)]
    [TestCase(127, true)]
    [TestCase(127.001, false)]
    [TestCase(128, false)]
    [TestCase(250, false)]
    [TestCase(double.NaN, false)]
    public void TheCamera_CanGiveOnlyTheseNumbers(double celsius, bool canGive) =>
        Assert.That(HeatLimits.CameraCanGive(celsius), Is.EqualTo(canGive));
}

using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat;

/// <summary>
/// A camera at rest says nothing of its heat. These hold when it counts as resting, and what its first number is worth
/// after a long rest and after a short one.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
public sealed class HeatRuleRestTests
{
    private static readonly TimeSpan TwoMinutes = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan FiveMinutes = TimeSpan.FromMinutes(5);

    private StagedHeatWatch _watch = null!;

    /// <summary>An Eye nobody has asked for anything yet.</summary>
    [SetUp]
    public void Begin() => _watch = new StagedHeatWatch();

    /// <summary>After 5 minutes of rest the first number alone says whether the camera is cool enough.</summary>
    [TestCase(44, HeatStage.Normal)]
    [TestCase(45, HeatStage.Warm)]
    [TestCase(46, HeatStage.Warm)]
    [TestCase(0, HeatStage.Warm)]
    [TestCase(-20, HeatStage.Warm)]
    public void AfterALongRest_TheFirstNumberDecides(double first, object stage)
    {
        GetTooWarm();
        Assert.That(_watch.Rest(FiveMinutes), Is.All.EqualTo(HeatStage.Warm), "while it rests");

        Assert.That(_watch.TakePhoto(first), Is.EqualTo(stage));
    }

    /// <summary>
    /// Such a first number stays worth what it was, so a camera that waits only for the Pi's chip needn't wait again.
    /// </summary>
    [Test]
    public void AFirstNumberThatWasCoolEnough_IsNotAskedTwice()
    {
        GetTooWarm();
        _watch.Rest(FiveMinutes, pi: 65);
        _watch.Rest(TimeSpan.FromMinutes(1), pi: 64);
        Assert.That(_watch.TakePhoto(44), Is.EqualTo(HeatStage.Warm), "while the Pi's chip waits");
        Assert.That(_watch.Photograph(TimeSpan.FromMinutes(1), 64, 44), Is.All.EqualTo(HeatStage.Warm), "and waits");

        Assert.That(_watch.Photograph(StagedHeatWatch.Round, 64, 44), Is.All.EqualTo(HeatStage.Normal));
    }

    /// <summary>
    /// After a rest of 40 seconds the first cool number only starts the 2 minutes, which one of 46 starts again.
    /// </summary>
    [TestCase(false, HeatStage.Normal)]
    [TestCase(true, HeatStage.Warm)]
    public void AfterAShortRest_ItTakesTwoMinutesOfCoolNumbers(bool isWarmInBetween, object stage)
    {
        _watch.Rest(FiveMinutes);
        GetTooWarm();
        _watch.Rest(TimeSpan.FromSeconds(40));
        Assert.That(_watch.TakePhoto(44), Is.EqualTo(HeatStage.Warm), "at the first cool one");

        _watch.Rest(TimeSpan.FromMinutes(1));
        if (isWarmInBetween) _watch.TakePhoto(46);
        _watch.Rest(TimeSpan.FromMinutes(1));

        Assert.That(_watch.TakePhoto(44), Is.EqualTo(stage));
    }

    /// <summary>
    /// A number from before a rest says nothing of a camera now. So when only the Pi's chip was too warm, the camera is
    /// asked once more all the same. That holds whatever the looks find of its power, since one that may be on can only
    /// be warmer.
    /// </summary>
    [Test]
    public void ACoolNumberFromBeforeTheRest_IsWorthNothing([Values] CameraPowerStatus power)
    {
        _watch.Photograph(FiveMinutes, StagedHeatWatch.Cool, StagedHeatWatch.Cool);
        _watch.Photograph(StagedHeatWatch.Round, 70, StagedHeatWatch.Cool);
        _watch.Power = power;

        Assert.That(_watch.Rest(FiveMinutes), Is.All.EqualTo(HeatStage.Warm), "while it rests");
        Assert.That(_watch.TakePhoto(StagedHeatWatch.Cool), Is.EqualTo(HeatStage.Normal), "once it is asked");
    }

    /// <summary>
    /// A rest begins in the round that first sees the power off, 10 seconds after the program was gone, never with the
    /// program's own end.
    /// </summary>
    [Test]
    public void ARest_BeginsWithTheFirstLookThatSeesThePowerOff()
    {
        _watch.Rule.TakeLook(TimeSpan.Zero, CameraPowerStatus.On, isProgramGone: true);
        LookUntil(TimeSpan.FromMinutes(10), StagedHeatWatch.Round, CameraPowerStatus.Off);

        Assert.Multiple(() =>
        {
            Assert.That(_watch.Rule.RestAt(TimeSpan.FromMinutes(10)), Is.EqualTo(new TimeSpan(0, 9, 50)));
            Assert.That(_watch.Rule.RestAt(new TimeSpan(0, 10, 10)), Is.EqualTo(TimeSpan.FromMinutes(10)));
        });
    }

    /// <summary>One look that sees the power on, or can't see it, begins the rest anew.</summary>
    [Test]
    public void OneOtherLook_BeginsTheRestAnew(
        [Values(CameraPowerStatus.On, CameraPowerStatus.NotKnown)] CameraPowerStatus between)
    {
        var nineMinutes = TimeSpan.FromMinutes(9);
        var again = nineMinutes + StagedHeatWatch.Round;
        LookUntil(nineMinutes, TimeSpan.Zero, CameraPowerStatus.Off);
        _watch.Rule.TakeLook(nineMinutes, between, isProgramGone: true);
        Assert.That(_watch.Rule.RestAt(nineMinutes), Is.Null, "at that look");

        LookUntil(again + FiveMinutes, again, CameraPowerStatus.Off);

        Assert.That(_watch.Rule.RestAt(again + FiveMinutes), Is.EqualTo(FiveMinutes));
    }

    /// <summary>
    /// A camera nobody can see the power of, or whose program is still there, never rests, though an hour passes. So
    /// its first cool number only starts the 2 minutes.
    /// </summary>
    [TestCase(CameraPowerStatus.NotKnown, true)]
    [TestCase(CameraPowerStatus.On, true)]
    [TestCase(CameraPowerStatus.Off, false)]
    public void ACameraThatMayBeOn_NeverRests(CameraPowerStatus power, bool isProgramGone)
    {
        _watch.Rule.JudgePi(TimeSpan.Zero, StagedHeatWatch.Cool);
        Assert.That(_watch.TakePhoto(48), Is.EqualTo(HeatStage.Warm), "too warm first");

        var hour = TimeSpan.FromHours(1);
        for (var at = StagedHeatWatch.Round; at <= hour; at += StagedHeatWatch.Round)
        {
            _watch.Rule.JudgePi(at, StagedHeatWatch.Cool);
            _watch.Rule.TakeLook(at, power, isProgramGone);
        }

        Assert.That(_watch.Rule.RestAt(hour), Is.Null, "no rest");
        _watch.Rule.WakeCamera(hour);
        Assert.That(_watch.Rule.JudgeCamera(hour, 44), Is.EqualTo(HeatStage.Warm), "and never cool");
    }

    /// <summary>A rest ends as soon as the camera is used, though no look saw it on.</summary>
    [Test]
    public void ARest_EndsWhenTheCameraIsUsed([Values] bool aPhotoCame)
    {
        _watch.Rest(FiveMinutes);
        Assert.That(_watch.Rule.RestAt(_watch.Now), Is.Not.Null, "resting first");

        if (aPhotoCame) _watch.Rule.JudgeCamera(_watch.Now, null);
        else _watch.Rule.WakeCamera(_watch.Now);
        Assert.That(_watch.Rule.RestAt(_watch.Now), Is.Null, "while it is used");

        _watch.Rest(TimeSpan.FromMinutes(1));
        Assert.That(_watch.Rule.RestAt(_watch.Now), Is.EqualTo(TimeSpan.FromSeconds(50)), "a rest of its own");
    }

    /// <summary>
    /// When nothing moves for eight hours the camera is never lost for its silence: it may open all that while. Its
    /// first number then counts at once, whatever it said before.
    /// </summary>
    [TestCase(48, HeatStage.Warm)]
    [TestCase(50, HeatStage.Stopped)]
    public void ANightWithoutMovement_LeavesItNormal_UntilTheFirstNumber(double first, object stage)
    {
        _watch.Photograph(StagedHeatWatch.Round, StagedHeatWatch.Cool, StagedHeatWatch.Cool);

        Assert.That(_watch.Rest(TimeSpan.FromHours(8)), Is.All.EqualTo(HeatStage.Normal), "all night");
        Assert.That(_watch.TakePhoto(first), Is.EqualTo(stage), "at the first number");
    }

    /// <summary>Gets the camera too warm with a photo of 48 °C, and the Pi's chip not.</summary>
    private void GetTooWarm()
    {
        _watch.Rest(StagedHeatWatch.Round);
        Assert.That(_watch.TakePhoto(48), Is.EqualTo(HeatStage.Warm), "too warm first");
    }

    /// <summary>Looks at the power every 10 seconds, from one moment until just before another.</summary>
    private void LookUntil(TimeSpan end, TimeSpan from, CameraPowerStatus power)
    {
        for (var at = from; at < end; at += StagedHeatWatch.Round) _watch.Rule.TakeLook(at, power, isProgramGone: true);
    }
}

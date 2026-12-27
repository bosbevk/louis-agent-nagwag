using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat;

/// <summary>
/// When a reading is lost, of the Pi's chip or of the camera's, and what it takes to have it back. While one is lost
/// the rule never says that all is normal.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatRuleLostReadingTests
{
    private static readonly TimeSpan LongestAge = TimeSpan.FromSeconds(32);
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private HeatRule _rule = null!;

    /// <summary>A camera that was cool, and one good reading of the Pi's chip, begun at 0 seconds.</summary>
    [SetUp]
    public void ReadBoth()
    {
        _rule = new HeatRule(HeatLimits.Highest);
        _rule.JudgePi(TimeSpan.Zero, 60);
        Assert.That(_rule.JudgeCamera(TimeSpan.Zero, 40), Is.EqualTo(HeatStage.Normal));
    }

    /// <summary>A reading of the Pi's chip counts until it is 32 seconds old, that age included.</summary>
    [Test]
    public void TheLastReading_CountsForThirtyTwoSeconds()
    {
        Assert.That(_rule.JudgeAt(LongestAge), Is.EqualTo(HeatStage.Normal), "at 32 seconds");
        Assert.That(_rule.JudgeAt(LongestAge + Tick), Is.Null, "a moment later");
    }

    /// <summary>Two reads that fail one after the other lose nothing when the third is good, a slow one too.</summary>
    [Test]
    public void TwoFailedReads_LoseNothing()
    {
        _rule.JudgePi(TimeSpan.FromSeconds(10), null);
        _rule.JudgePi(TimeSpan.FromSeconds(20), null);
        Assert.That(_rule.JudgeAt(TimeSpan.FromSeconds(30.5)), Is.EqualTo(HeatStage.Normal), "while the third is out");

        _rule.JudgePi(TimeSpan.FromSeconds(30), 60);

        Assert.That(_rule.JudgeAt(TimeSpan.FromSeconds(33)), Is.EqualTo(HeatStage.Normal), "once it is in");
    }

    /// <summary>
    /// Once the Pi's chip was lost it is trusted only after 2 minutes under 65 °C, as after too warm. That holds too
    /// when nobody asked in the meantime and only the next reading shows how long there was none.
    /// </summary>
    [Test]
    public void AChipThatWasLost_IsTrustedAfterTwoMinutes([Values] bool somebodyAsked)
    {
        var back = TimeSpan.FromMinutes(1);
        if (somebodyAsked) Assert.That(_rule.JudgeAt(back), Is.Null, "while it is lost");

        var trusted = back + TimeSpan.FromMinutes(2);
        Assert.That(ReadFrom(back, trusted, 64), Is.All.EqualTo(HeatStage.Warm), "for 2 minutes");
        Assert.That(ReadFrom(trusted, trusted + StagedHeatWatch.Round, 64), Is.All.EqualTo(HeatStage.Normal));
    }

    /// <summary>A chip that comes back at 66 °C stays doubted, though that alone was never too warm.</summary>
    [Test]
    public void AChipThatWasLost_AndComesBackAt66_IsNotTrusted()
    {
        var back = TimeSpan.FromMinutes(1);

        Assert.That(ReadFrom(back, back + TimeSpan.FromMinutes(10), 66), Is.All.EqualTo(HeatStage.Warm));
    }

    /// <summary>
    /// With a first reading that failed nobody can say that all is normal. The first photo then decides only whether it
    /// is worse than that, and once the chip is read it goes the ordinary way back.
    /// </summary>
    [TestCase(1, null)]
    [TestCase(47, null)]
    [TestCase(48, HeatStage.Warm)]
    [TestCase(50, HeatStage.Stopped)]
    public void AStartThatCannotReadThePi_IsNeverNormal(double firstPhoto, object? stage)
    {
        var rule = new HeatRule(HeatLimits.Highest);
        Assert.That(rule.JudgePi(TimeSpan.Zero, null), Is.Null, "at the failed read");
        Assert.That(rule.JudgeCamera(TimeSpan.Zero, firstPhoto), Is.EqualTo(stage), "at the first photo");

        Assert.That(rule.JudgePi(StagedHeatWatch.Round, 60), Is.EqualTo(stage ?? HeatStage.Warm), "once it is read");
    }

    /// <summary>
    /// A photo that comes without a number, or with one its chip can't have, leaves nobody able to say that all is
    /// normal, whatever the last photo said and the first one of all too.
    /// </summary>
    [Test]
    public void APhotoWithoutANumber_IsNeverNormal_UntilOneHasIt(
        [Values(null, 0.0, -20.0, 128.0)] double? none, [Values] bool isTheFirstPhoto)
    {
        var watch = new StagedHeatWatch();
        watch.Rest(StagedHeatWatch.Round, pi: 60);
        if (!isTheFirstPhoto) watch.TakePhoto(40);

        Assert.That(watch.TakePhoto(none), Is.Null, "at that photo");
        Assert.That(watch.Rest(TimeSpan.FromHours(1), pi: 60), Is.All.Null, "for an hour of rest");
        Assert.That(watch.TakePhoto(47), Is.EqualTo(HeatStage.Normal), "at the next number");
    }

    /// <summary>One number the chip can have ends it at once, and is judged like any other.</summary>
    [TestCase(47, HeatStage.Normal)]
    [TestCase(48, HeatStage.Warm)]
    [TestCase(50, HeatStage.Stopped)]
    public void AfterAPhotoWithoutANumber_TheNextOneDecides(double next, object stage)
    {
        Assert.That(_rule.JudgeCamera(StagedHeatWatch.Round, null), Is.Null, "without one");

        Assert.That(_rule.JudgeCamera(StagedHeatWatch.Round, next), Is.EqualTo(stage));
    }

    /// <summary>A Pi that is too warm or too hot is said all the same, though the last photo had no number.</summary>
    [TestCase(70, HeatStage.Warm)]
    [TestCase(75, HeatStage.Stopped)]
    public void AfterAPhotoWithoutANumber_AWarmPiIsStillSaid(double pi, object stage)
    {
        Assert.That(_rule.JudgeCamera(StagedHeatWatch.Round, null), Is.Null, "without one");

        Assert.That(_rule.JudgePi(StagedHeatWatch.Round, pi), Is.EqualTo(stage));
    }

    /// <summary>A camera nobody has asked yet isn't one that couldn't say, so an hour of that is normal.</summary>
    [Test]
    public void ACameraNobodyHasAsked_IsNormal() =>
        Assert.That(new StagedHeatWatch().Rest(TimeSpan.FromHours(1), pi: 60), Is.All.EqualTo(HeatStage.Normal));

    /// <summary>
    /// Reads the Pi's chip every 10 seconds from one moment until just before another, each time with a cool photo, and
    /// gives what the rule said.
    /// </summary>
    private List<HeatStage?> ReadFrom(TimeSpan first, TimeSpan end, double pi)
    {
        List<HeatStage?> said = [];
        for (var at = first; at < end; at += StagedHeatWatch.Round)
        {
            _rule.JudgePi(at, pi);
            said.Add(_rule.JudgeCamera(at, StagedHeatWatch.Cool));
        }

        return said;
    }
}

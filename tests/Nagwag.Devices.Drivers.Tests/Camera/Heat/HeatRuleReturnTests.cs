using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Rigs;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat;

/// <summary>
/// The way back from too warm: both chips under their own lower number, and that for 2 minutes, by numbers that were
/// really read.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
public sealed class HeatRuleReturnTests
{
    /// <summary>The smallest step of the watch's time.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    private static readonly TimeSpan TwoMinutes = TimeSpan.FromMinutes(2);

    private StagedHeatWatch _watch = null!;

    /// <summary>An Eye that has just got too warm, by both its chips.</summary>
    [SetUp]
    public void GetTooWarm()
    {
        _watch = new StagedHeatWatch();
        _watch.Rule.JudgePi(TimeSpan.Zero, 70);
        Assert.That(_watch.TakePhoto(48), Is.EqualTo(HeatStage.Warm), "too warm first");
    }

    /// <summary>Just under 65 and 45 °C is cool enough once it has lasted 2 minutes, and not a moment before.</summary>
    [Test]
    public void BothCoolEnough_ForTwoMinutes_IsNormalAgain()
    {
        var since = StagedHeatWatch.Round;
        Assert.That(JudgeBoth(since), Is.EqualTo(HeatStage.Warm), "at once");
        KeepThePiRead(since, 64.999);

        Assert.That(JudgeBoth(since + TwoMinutes - Tick), Is.EqualTo(HeatStage.Warm), "a moment too early");
        Assert.That(JudgeBoth(since + TwoMinutes), Is.EqualTo(HeatStage.Normal), "after 2 minutes");
    }

    /// <summary>Each chip has 2 minutes of its own, so the one that cooled last decides.</summary>
    [Test]
    public void EachChip_WaitsItsOwnTwoMinutes([Values] bool thePiCoolsLast)
    {
        double pi = thePiCoolsLast ? 65 : 64;
        double camera = thePiCoolsLast ? 44 : 45;
        _watch.Photograph(TimeSpan.FromMinutes(1), pi, camera);

        var said = _watch.Photograph(TwoMinutes, 64, 44);
        Assert.That(said, Is.All.EqualTo(HeatStage.Warm), "while the last one waits");

        Assert.That(_watch.Photograph(StagedHeatWatch.Round, 64, 44), Is.All.EqualTo(HeatStage.Normal));
    }

    /// <summary>
    /// At 65 or 45 °C itself a chip isn't cool enough, however long that lasts and however cool the other one is.
    /// </summary>
    [TestCase(65, 45)]
    [TestCase(65, 30)]
    [TestCase(50, 45)]
    public void AtTheLowerNumberItself_ItStaysTooWarm(double pi, double camera) =>
        Assert.That(_watch.Photograph(TimeSpan.FromMinutes(5), pi, camera), Is.All.EqualTo(HeatStage.Warm));

    /// <summary>One number that isn't cool enough starts the 2 minutes again.</summary>
    [TestCase(65, 44)]
    [TestCase(64, 45)]
    public void OneNumberInBetween_StartsTheWaitAgain(double pi, double camera)
    {
        var almost = TimeSpan.FromSeconds(110);

        var before = _watch.Photograph(almost, 64, 44);
        var between = _watch.Photograph(StagedHeatWatch.Round, pi, camera);
        var after = _watch.Photograph(almost, 64, 44);

        Assert.That(before.Concat(between).Concat(after), Is.All.EqualTo(HeatStage.Warm));
    }

    /// <summary>
    /// A minute of cool numbers, then a photo that fails after saying 46. That isn't cool enough, so 2 minutes after
    /// the first cool number the camera is too warm still.
    /// </summary>
    [Test]
    public void AFailedPhotoThatSaid46_BeginsTheCoolTimeAnew()
    {
        _watch.Photograph(StagedHeatWatch.Round + TimeSpan.FromMinutes(1), 64, 44);

        _watch.Rule.WakeCamera(_watch.Now);
        _watch.Rule.JudgeFailedPhoto(_watch.Now, 46, hadTheCamera: true);

        Assert.That(_watch.Photograph(TimeSpan.FromMinutes(1), 64, 44), Is.All.EqualTo(HeatStage.Warm));
    }

    /// <summary>A single cool number isn't 2 minutes of them, however long nothing follows it.</summary>
    [Test]
    public void OneCoolNumber_AndThenNone_IsNotEnough([Values] bool thePiFallsSilent)
    {
        double? pi = thePiFallsSilent ? null : 64;
        double? camera = thePiFallsSilent ? 44 : null;
        _watch.Photograph(StagedHeatWatch.Round, 64, 44);

        Assert.That(_watch.Photograph(TimeSpan.FromMinutes(5), pi, camera), Is.All.EqualTo(HeatStage.Warm));
    }

    /// <summary>
    /// A photo without a number leaves it too warm, though its chip had cooled for long enough by then. The next number
    /// that is cool ends it.
    /// </summary>
    [Test]
    public void APhotoWithoutANumber_LeavesItTooWarm_UntilTheNextNumber()
    {
        _watch.Photograph(TwoMinutes, 65, 44);
        _watch.Photograph(TwoMinutes, 64, 44);
        Assert.That(_watch.TakePhoto(null), Is.EqualTo(HeatStage.Warm), "at that photo");

        var next = _watch.Now + StagedHeatWatch.Round;
        Assert.That(_watch.Rule.JudgePi(next, 64), Is.EqualTo(HeatStage.Warm), "though the Pi's chip is done");
        Assert.That(_watch.Rule.JudgeCamera(next, 44), Is.EqualTo(HeatStage.Normal), "at the next number");
    }

    /// <summary>One reading of 20 °C among many of 72 changes nothing.</summary>
    [Test]
    public void OneCoolReading_AmongWarmOnes_ChangesNothing()
    {
        var before = _watch.Photograph(TwoMinutes, 72, 44);
        var between = _watch.Photograph(StagedHeatWatch.Round, 20, 44);
        var after = _watch.Photograph(TwoMinutes, 72, 44);

        Assert.That(before.Concat(between).Concat(after), Is.All.EqualTo(HeatStage.Warm));
    }

    /// <summary>
    /// Around the number where too warm begins it is one change and no more, never an opening and a closing by turns.
    /// </summary>
    [TestCase(69.999, 70, 40, 40)]
    [TestCase(40, 40, 47, 48)]
    public void AnHourAroundTheLimit_IsOneChange(double lowPi, double highPi, double lowCamera, double highCamera)
    {
        var watch = new StagedHeatWatch();
        List<HeatStage?> said = [];
        while (watch.Now < TimeSpan.FromHours(1))
        {
            said.AddRange(watch.Photograph(StagedHeatWatch.Round, lowPi, lowCamera));
            said.AddRange(watch.Photograph(StagedHeatWatch.Round, highPi, highCamera));
        }

        Assert.That(said.Zip(said.Skip(1)).Count(pair => pair.First != pair.Second), Is.EqualTo(1));
    }

    /// <summary>An hour of cool numbers from both chips doesn't end a stop.</summary>
    [Test]
    public void AnHourOfCoolNumbers_DoesNotEndAStop()
    {
        _watch.Rule.JudgePi(TimeSpan.Zero, 75);

        var said = _watch.Photograph(TimeSpan.FromHours(1), StagedHeatWatch.Cool, StagedHeatWatch.Cool);

        Assert.That(said, Is.All.EqualTo(HeatStage.Stopped));
    }

    /// <summary>Hands over one number from each chip, each just cool enough.</summary>
    private HeatStage? JudgeBoth(TimeSpan at)
    {
        _watch.Rule.JudgePi(at, 64.999);
        return _watch.Rule.JudgeCamera(at, 44);
    }

    /// <summary>Reads the Pi's chip often enough for the next 2 minutes that its number never gets too old.</summary>
    private void KeepThePiRead(TimeSpan since, double celsius)
    {
        for (var at = since; at < since + TwoMinutes; at += StagedHeatWatch.Round) _watch.Rule.JudgePi(at, celsius);
    }
}

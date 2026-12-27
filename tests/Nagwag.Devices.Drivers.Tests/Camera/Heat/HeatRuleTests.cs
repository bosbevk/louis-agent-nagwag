using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat;

/// <summary>
/// The rule that says how much a warm camera may do, handed one reading after another: where each limit begins, which
/// of the two chips counts, and what it takes to be cool again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
public sealed class HeatRuleTests
{
    /// <summary>A temperature at which either chip is cool.</summary>
    private const double Cool = 40;

    private HeatRule _rule = null!;

    /// <summary>A rule that has been handed nothing.</summary>
    [SetUp]
    public void Begin() => _rule = new HeatRule(HeatLimits.Highest);

    /// <summary>The Pi's chip is too warm from 70 °C and too hot from 75, those very numbers included.</summary>
    [TestCase(69.999, HeatStage.Normal)]
    [TestCase(70, HeatStage.Warm)]
    [TestCase(74.999, HeatStage.Warm)]
    [TestCase(75, HeatStage.Stopped)]
    public void EachLimit_CountsFromItsVeryNumber_ForThePi(double celsius, object stage)
    {
        _rule.JudgeCamera(Cool);

        Assert.That(_rule.JudgePi(celsius), Is.EqualTo(stage));
    }

    /// <summary>
    /// The camera's chip is too warm from 48 °C and too hot from 50, those very numbers included, however cool the Pi.
    /// </summary>
    [TestCase(47, HeatStage.Normal)]
    [TestCase(48, HeatStage.Warm)]
    [TestCase(49, HeatStage.Warm)]
    [TestCase(50, HeatStage.Stopped)]
    public void EachLimit_CountsFromItsVeryNumber_ForTheCamera(double celsius, object stage)
    {
        _rule.JudgePi(Cool);

        Assert.That(_rule.JudgeCamera(celsius), Is.EqualTo(stage));
    }

    /// <summary>
    /// A number the Pi's chip can't have, or none, ends nothing: too warm stays too warm. The nearest ones it can have
    /// do count, as cool and as too hot.
    /// </summary>
    [TestCase(null, HeatStage.Warm)]
    [TestCase(9.999, HeatStage.Warm)]
    [TestCase(10, HeatStage.Normal)]
    [TestCase(99.999, HeatStage.Stopped)]
    [TestCase(100, HeatStage.Warm)]
    public void ANumberThePiCannotHave_IsNeverCool(double? celsius, object stage)
    {
        _rule.JudgeCamera(Cool);
        Assert.That(_rule.JudgePi(70), Is.EqualTo(HeatStage.Warm), "too warm first");

        Assert.That(_rule.JudgePi(celsius), Is.EqualTo(stage));
    }

    /// <summary>
    /// A number the camera's chip can't have, or none, ends nothing either. From 50 °C up to its highest number of all
    /// it is too hot.
    /// </summary>
    [TestCase(null, HeatStage.Warm)]
    [TestCase(-20, HeatStage.Warm)]
    [TestCase(0, HeatStage.Warm)]
    [TestCase(1, HeatStage.Normal)]
    [TestCase(80, HeatStage.Stopped)]
    [TestCase(81, HeatStage.Stopped)]
    [TestCase(127, HeatStage.Stopped)]
    [TestCase(128, HeatStage.Warm)]
    [TestCase(250, HeatStage.Warm)]
    public void ANumberTheCameraCannotHave_IsNeverCool(double? celsius, object stage)
    {
        _rule.JudgePi(Cool);
        Assert.That(_rule.JudgeCamera(48), Is.EqualTo(HeatStage.Warm), "too warm first");

        Assert.That(_rule.JudgeCamera(celsius), Is.EqualTo(stage));
    }

    /// <summary>The worse of the two decides, whichever of them that is and whichever was read last.</summary>
    [Test]
    public void TheWorseOfTheTwo_Decides([Values] bool thePiComesLast)
    {
        Assert.Multiple(() =>
        {
            Assert.That(StageAt(pi: 60, camera: 48), Is.EqualTo(HeatStage.Warm), "normal and warm");
            Assert.That(StageAt(pi: 70, camera: 40), Is.EqualTo(HeatStage.Warm), "warm and normal");
            Assert.That(StageAt(pi: 70, camera: 50), Is.EqualTo(HeatStage.Stopped), "warm and stop");
            Assert.That(StageAt(pi: 75, camera: 48), Is.EqualTo(HeatStage.Stopped), "stop and warm");
        });

        HeatStage? StageAt(double pi, double camera)
        {
            var rule = new HeatRule(HeatLimits.Highest);
            if (thePiComesLast) rule.JudgeCamera(camera);
            rule.JudgePi(pi);
            if (!thePiComesLast) rule.JudgeCamera(camera);

            return rule.Stage;
        }
    }

    /// <summary>
    /// Too warm ends only once both chips are under 65 and 45 °C. At those very numbers, or with only one of the two
    /// under its own, it goes on.
    /// </summary>
    [TestCase(65, 45, HeatStage.Warm)]
    [TestCase(65, 30, HeatStage.Warm)]
    [TestCase(50, 45, HeatStage.Warm)]
    [TestCase(64.999, 44, HeatStage.Normal)]
    public void TooWarm_EndsOnlyOnceBothAreCoolEnough(double pi, double camera, object stage)
    {
        _rule.JudgePi(70);
        Assert.That(_rule.JudgeCamera(48), Is.EqualTo(HeatStage.Warm), "too warm first");

        _rule.JudgePi(pi);

        Assert.That(_rule.JudgeCamera(camera), Is.EqualTo(stage));
    }

    /// <summary>One reading that is too hot is enough to stop, and cool ones after it don't end that.</summary>
    [Test]
    public void OneReadingThatIsTooHot_Stops()
    {
        _rule.JudgeCamera(Cool);
        _rule.JudgePi(60);

        Assert.That(_rule.JudgePi(75), Is.EqualTo(HeatStage.Stopped), "at that one");
        Assert.That(_rule.JudgePi(60), Is.EqualTo(HeatStage.Stopped), "at the next one");
        Assert.That(_rule.JudgeCamera(Cool), Is.EqualTo(HeatStage.Stopped), "with both cool");
    }

    /// <summary>
    /// A camera that was never read may open once the Pi's chip isn't too warm, since it can't say anything before its
    /// first photo. That photo's number then decides.
    /// </summary>
    [TestCase(40, 47, HeatStage.Normal)]
    [TestCase(40, 48, HeatStage.Warm)]
    [TestCase(69.999, 47, HeatStage.Normal)]
    [TestCase(69.999, 50, HeatStage.Stopped)]
    public void AStart_GoesByThePi_AndThenByTheFirstPhoto(double pi, double firstPhoto, object stage)
    {
        Assert.That(_rule.JudgePi(pi), Is.EqualTo(HeatStage.Normal), "before the first photo");

        Assert.That(_rule.JudgeCamera(firstPhoto), Is.EqualTo(stage));
    }

    /// <summary>
    /// With no number from the Pi's chip nobody says that the camera may stay open, however cool it says it is itself.
    /// </summary>
    [Test]
    public void APiNobodyCanRead_IsNeverNormal()
    {
        Assert.That(_rule.Stage, Is.Null, "with nothing read");
        Assert.That(_rule.JudgeCamera(Cool), Is.Null, "with a cool camera");
        Assert.That(_rule.JudgePi(100), Is.Null, "with a number it can't have");

        Assert.That(_rule.JudgePi(60), Is.EqualTo(HeatStage.Normal), "once it is read");
        Assert.That(_rule.JudgePi(null), Is.Null, "once it can't be read any more");
    }
}

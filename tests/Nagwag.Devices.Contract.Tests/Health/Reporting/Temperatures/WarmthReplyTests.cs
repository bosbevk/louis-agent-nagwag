using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Health.Reporting.Temperatures.Camera;
using Nagwag.Devices.Contract.Measuring;
using static Nagwag.Devices.Contract.Health.Reporting.Temperatures.Thermometer;

namespace Nagwag.Devices.Contract.Tests.Health.Reporting.Temperatures;

/// <summary>
/// An Eye's warmth always says how it is with the Pi's chip, says it once, and holds no number that was read after it
/// was told. What its heat lets the camera do stands beside both chips and their limits, or not at all.
/// </summary>
public sealed class WarmthReplyTests
{
    private static readonly DateTimeOffset AnsweredAt = new(2027, 1, 10, 18, 0, 7, TimeSpan.Zero);
    private static readonly LimitsReply OfThePi = new(warmFrom: 70, stopFrom: 75, coolUnder: 65);
    private static readonly LimitsReply OfTheCamera = new(warmFrom: 48, stopFrom: 50, coolUnder: 45);

    /// <summary>A camera whose heat keeps it from nothing.</summary>
    private static readonly CameraHeatReply Cool = new(WarmthStage.Normal, null, null, SeesTheCameraOff: true);

    /// <summary>A number read at the very moment of the answer is kept, and so is a chip that can't be read.</summary>
    [Test]
    public void ANumberReadAtTheAnswer_AndAReason_AreMade()
    {
        var read = new WarmthReply(AnsweredAt, [ReadOn(AnsweredAt)], camera: null);
        var missing = new WarmthReply(AnsweredAt, [Unread(PiChip)], camera: null);

        Assert.Multiple(() =>
        {
            Assert.That(read.Temperatures, Is.EqualTo(new[] { ReadOn(AnsweredAt) }));
            Assert.That(missing.Temperatures, Is.EqualTo(new[] { Unread(PiChip) }));
            Assert.That(read.AnsweredAtUtc, Is.EqualTo(AnsweredAt));
        });
    }

    /// <summary>A warmth with no word on the Pi's chip is refused.</summary>
    [Test]
    public void WithoutThePi_ItIsRefused() =>
        Assert.That(() => new WarmthReply(AnsweredAt, [], camera: null), Refuses("temperatures"));

    /// <summary>Two words on one chip are refused, though each could be true.</summary>
    [Test]
    public void WithThePiTwice_ItIsRefused() =>
        Assert.That(() => new WarmthReply(AnsweredAt, [ReadOn(AnsweredAt), Unread(PiChip)], camera: null),
            Refuses("temperatures"));

    /// <summary>A number read a moment after the answer is refused, since its age would be under nothing.</summary>
    [Test]
    public void ANumberReadAfterTheAnswer_IsRefused() =>
        Assert.That(() => new WarmthReply(AnsweredAt, [ReadOn(AnsweredAt.AddTicks(1))], camera: null),
            Refuses("temperatures"));

    /// <summary>What the heat lets the camera do is made beside both chips with their limits.</summary>
    [Test]
    public void ACamerasHeat_BesideBothChipsAndTheirLimits_IsMade() =>
        Assert.That(new WarmthReply(AnsweredAt, [Unread(PiChip, OfThePi), Unread(CameraChip, OfTheCamera)], Cool)
            .Camera, Is.EqualTo(Cool));

    /// <summary>
    /// What the heat lets the camera do is refused without the camera's chip, and with limits on one of the two chips
    /// alone, whichever it is. So are the camera's chip and any limits without it.
    /// </summary>
    [Test]
    public void ACamerasHeat_AndWhatBelongsToIt_StandTogetherOrNotAtAll() =>
        Assert.Multiple(() =>
        {
            Assert.That(() => new WarmthReply(AnsweredAt, [Unread(PiChip, OfThePi)], Cool), Refuses("camera"),
                "a heat without the camera's chip");
            Assert.That(
                () => new WarmthReply(AnsweredAt, [Unread(PiChip, OfThePi), Unread(CameraChip)], Cool),
                Refuses("temperatures"), "no limits on the camera's chip");
            Assert.That(
                () => new WarmthReply(AnsweredAt, [Unread(PiChip), Unread(CameraChip, OfTheCamera)], Cool),
                Refuses("temperatures"), "no limits on the Pi's chip");
            Assert.That(() => new WarmthReply(AnsweredAt, [Unread(PiChip), Unread(CameraChip)], camera: null),
                Refuses("camera"), "the camera's chip without a heat");
            Assert.That(() => new WarmthReply(AnsweredAt, [Unread(PiChip, OfThePi)], camera: null),
                Refuses("temperatures"), "limits without a heat");
        });

    /// <summary>Limits that are out of order are refused, and so are two that are the same.</summary>
    [TestCase(70, 75, 71)]
    [TestCase(70, 75, 70)]
    [TestCase(76, 75, 65)]
    [TestCase(75, 75, 65)]
    public void LimitsOutOfOrder_AreRefused(double warmFrom, double stopFrom, double coolUnder) =>
        Assert.That(() => new LimitsReply(warmFrom, stopFrom, coolUnder), Refuses("warmFrom"));

    /// <summary>The Pi's chip with a number read at this time.</summary>
    private static TemperatureReply ReadOn(DateTimeOffset readAt) =>
        new(PiChip, new MeasurementReply(true, 58.532), readAt, missing: null, limits: null);

    /// <summary>A chip when it can't be read, held to these limits or to none.</summary>
    private static TemperatureReply Unread(Thermometer chip, LimitsReply? limits = null) =>
        new(chip, new MeasurementReply(false, null), readAtUtc: null, MissingTemperature.Unreadable, limits);

    /// <summary>A refusal that names what was wrong.</summary>
    private static NUnit.Framework.Constraints.Constraint Refuses(string what) =>
        Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo(what);
}

using Nagwag.Devices.Contract.Health.Reporting.Temperatures;
using Nagwag.Devices.Contract.Measuring;
using static Nagwag.Devices.Contract.Health.Reporting.Temperatures.Thermometer;

namespace Nagwag.Devices.Contract.Tests.Health.Reporting.Temperatures;

/// <summary>
/// An Eye's warmth always says how it is with the Pi's chip, says it once, and holds no number that was read after it
/// was told.
/// </summary>
public sealed class WarmthReplyTests
{
    private static readonly DateTimeOffset AnsweredAt = new(2027, 1, 10, 18, 0, 7, TimeSpan.Zero);

    /// <summary>A number read at the very moment of the answer is kept, and so is a chip that can't be read.</summary>
    [Test]
    public void ANumberReadAtTheAnswer_AndAReason_AreMade()
    {
        var read = new WarmthReply(AnsweredAt, [ReadOn(AnsweredAt)]);
        var missing = new WarmthReply(AnsweredAt, [Unread()]);

        Assert.Multiple(() =>
        {
            Assert.That(read.Temperatures, Is.EqualTo(new[] { ReadOn(AnsweredAt) }));
            Assert.That(missing.Temperatures, Is.EqualTo(new[] { Unread() }));
            Assert.That(read.AnsweredAtUtc, Is.EqualTo(AnsweredAt));
        });
    }

    /// <summary>A warmth with no word on the Pi's chip is refused.</summary>
    [Test]
    public void WithoutThePi_ItIsRefused() =>
        Assert.That(() => new WarmthReply(AnsweredAt, []), Refuses("temperatures"));

    /// <summary>Two words on one chip are refused, though each could be true.</summary>
    [Test]
    public void WithThePiTwice_ItIsRefused() =>
        Assert.That(() => new WarmthReply(AnsweredAt, [ReadOn(AnsweredAt), Unread()]), Refuses("temperatures"));

    /// <summary>A number read a moment after the answer is refused, since its age would be under nothing.</summary>
    [Test]
    public void ANumberReadAfterTheAnswer_IsRefused() =>
        Assert.That(() => new WarmthReply(AnsweredAt, [ReadOn(AnsweredAt.AddTicks(1))]), Refuses("temperatures"));

    /// <summary>The Pi's chip with a number read at this time.</summary>
    private static TemperatureReply ReadOn(DateTimeOffset readAt) =>
        new(PiChip, new MeasurementReply(true, 58.532), readAt, missing: null);

    /// <summary>The Pi's chip when it can't be read.</summary>
    private static TemperatureReply Unread() =>
        new(PiChip, new MeasurementReply(false, null), readAtUtc: null, MissingTemperature.Unreadable);

    /// <summary>A refusal that names what was wrong.</summary>
    private static NUnit.Framework.Constraints.Constraint Refuses(string what) =>
        Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo(what);
}

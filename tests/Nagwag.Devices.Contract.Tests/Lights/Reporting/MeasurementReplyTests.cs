using System.Text.Json;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Lights.Reporting;

namespace Nagwag.Devices.Contract.Tests.Lights.Reporting;

/// <summary>
/// A reading as it travels is a flag and a number that agree, the number finite, and it reads back as it was written.
/// </summary>
public sealed class MeasurementReplyTests
{
    /// <summary>A number with the flag down is refused, and says which part is wrong.</summary>
    [Test]
    public void ANumberWithoutTheFlag_IsRefused() =>
        Assert.That(() => new MeasurementReply(false, 1.5),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("Value"));

    /// <summary>The flag up with no number is refused, and says which part is wrong.</summary>
    [Test]
    public void TheFlagWithoutANumber_IsRefused() =>
        Assert.That(() => new MeasurementReply(true, null),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("Value"));

    /// <summary>A number that isn't finite is refused, and says which part is wrong.</summary>
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(double.NegativeInfinity)]
    public void ANumberThatIsntFinite_IsRefused(double value) =>
        Assert.That(() => new MeasurementReply(true, value),
            Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("Value"));

    /// <summary>A reading taken keeps its number, and a reading not taken keeps none.</summary>
    [Test]
    public void Of_KeepsBothCases() =>
        Assert.Multiple(() =>
        {
            Assert.That(MeasurementReply.Of(Measurement.Of(2.5)), Is.EqualTo(new MeasurementReply(true, 2.5)));
            Assert.That(MeasurementReply.Of(Measurement.NotMeasured), Is.EqualTo(new MeasurementReply(false, null)));
        });

    /// <summary>
    /// The record reads back in C# with both cases kept, a zero staying a zero, once written as JSON. The wire's exact
    /// text is pinned by the service's test of the lights' reading.
    /// </summary>
    [TestCase(true, 0.0)]
    [TestCase(true, 2.5)]
    [TestCase(false, null)]
    public void AReply_ReadsBackAsItWasWritten(bool measured, double? value)
    {
        var reply = new MeasurementReply(measured, value);

        var json = JsonSerializer.Serialize(reply, JsonSerializerOptions.Web);

        Assert.That(JsonSerializer.Deserialize<MeasurementReply>(json, JsonSerializerOptions.Web), Is.EqualTo(reply));
    }
}

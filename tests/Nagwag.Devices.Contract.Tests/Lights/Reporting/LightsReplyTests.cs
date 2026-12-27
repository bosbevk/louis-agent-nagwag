using System.Text.Json;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.Lights.Reporting;
using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Devices.Contract.Tests.Lights.Reporting;

/// <summary>
/// The lights' reading as it travels carries each measurement as taken or not, and the UTC moment it was read.
/// </summary>
public sealed class LightsReplyTests
{
    private static readonly DateTimeOffset ReadAt = new(2026, 12, 12, 21, 30, 0, TimeSpan.Zero);

    /// <summary>A sample with both readings taken gives both numbers and its time.</summary>
    [Test]
    public void Of_AMeasuredSample_KeepsBothNumbersAndTheTime()
    {
        var sample = new LightsSample(new LightsReading(Measurement.Of(0.8), Measurement.Of(41)), ReadAt);

        Assert.That(LightsReply.Of(sample), Is.EqualTo(
            new LightsReply(new MeasurementReply(true, 0.8), new MeasurementReply(true, 41), ReadAt)));
    }

    /// <summary>A reading not taken travels as not taken, beside one that was.</summary>
    [Test]
    public void Of_ASampleMissingAReading_KeepsWhichWasNotTaken()
    {
        var sample = new LightsSample(new LightsReading(Measurement.NotMeasured, Measurement.Of(41)), ReadAt);

        Assert.That(LightsReply.Of(sample), Is.EqualTo(
            new LightsReply(new MeasurementReply(false, null), new MeasurementReply(true, 41), ReadAt)));
    }

    /// <summary>
    /// The record reads back in C# with both cases and its time kept, once written as JSON. The wire's exact text is
    /// pinned by the service's test of the lights' reading.
    /// </summary>
    [Test]
    public void AReply_ReadsBackAsItWasWritten()
    {
        var reply = new LightsReply(new MeasurementReply(false, null), new MeasurementReply(true, 41), ReadAt);

        var json = JsonSerializer.Serialize(reply, JsonSerializerOptions.Web);

        Assert.That(JsonSerializer.Deserialize<LightsReply>(json, JsonSerializerOptions.Web), Is.EqualTo(reply));
    }
}

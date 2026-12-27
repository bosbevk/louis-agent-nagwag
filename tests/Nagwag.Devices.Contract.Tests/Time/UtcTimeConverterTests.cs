using System.Text.Json;
using Nagwag.Devices.Contract.Lights.Reporting;
using Nagwag.Devices.Contract.Measuring;

namespace Nagwag.Devices.Contract.Tests.Time;

/// <summary>
/// A time on our wires is written in UTC with a Z, and only a time written that way is read back.
/// </summary>
public sealed class UtcTimeConverterTests
{
    private static readonly MeasurementReply Taken = new(true, 0.8);

    /// <summary>A lights' reply made at this time, written as the wire writes it.</summary>
    private static string Write(DateTimeOffset readAt) =>
        JsonSerializer.Serialize(new LightsReply(Taken, Taken, readAt), JsonSerializerOptions.Web);

    /// <summary>A lights' reply as it arrives on the wire, with the given text for its time.</summary>
    private static string Wire(string readAt) =>
        $$"""
          {"currentAmps":{"measured":true,"value":0.8},"boardCelsius":{"measured":false},"readAtUtc":{{readAt}}}
          """;

    /// <summary>A reading made at a UTC moment is written with that moment and a Z.</summary>
    [Test]
    public void AUtcTime_IsWrittenWithAZ()
    {
        var readAt = new DateTimeOffset(2026, 12, 12, 21, 30, 0, 125, TimeSpan.Zero);

        Assert.That(Write(readAt), Does.Contain("\"readAtUtc\":\"2026-12-12T21:30:00.125Z\""));
    }

    /// <summary>A time given with an offset is written as the same instant in UTC.</summary>
    [Test]
    public void ATimeWithAnOffset_IsWrittenAsTheSameInstantWithAZ()
    {
        var readAt = new DateTimeOffset(2026, 12, 12, 23, 30, 0, 125, TimeSpan.FromHours(2));

        Assert.That(Write(readAt), Does.Contain("\"readAtUtc\":\"2026-12-12T21:30:00.125Z\""));
    }

    /// <summary>A time written with a Z reads back as the same instant.</summary>
    [Test]
    public void ATimeWithAZ_ReadsBackEqual()
    {
        var reply = JsonSerializer.Deserialize<LightsReply>(Wire("\"2026-12-12T21:30:00.125Z\""),
            JsonSerializerOptions.Web);

        Assert.That(reply!.ReadAtUtc, Is.EqualTo(new DateTimeOffset(2026, 12, 12, 21, 30, 0, 125, TimeSpan.Zero)));
    }

    /// <summary>Anything that is not a string ending in Z is refused: another offset, none, a number or null.</summary>
    [TestCase("\"2026-12-12T21:30:00+00:00\"")]
    [TestCase("\"2026-12-12T21:30:00+02:00\"")]
    [TestCase("\"2026-12-12T21:30:00\"")]
    [TestCase("\"2026-12-12T21:30:00z\"")]
    [TestCase("1765575000")]
    [TestCase("null")]
    public void ATimeNotWrittenWithAZ_IsRefused(string readAt)
    {
        Assert.That(
            () => JsonSerializer.Deserialize<LightsReply>(Wire(readAt), JsonSerializerOptions.Web),
            Throws.InstanceOf<JsonException>());
    }
}

using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Presence;

/// <summary>
/// The presence driver's notes on the device's log: one line for each, in the program's own words, at the level its
/// cause is given, with a failure the note carries on the same line, cleaned.
/// </summary>
public sealed class PresenceLogTests
{
    /// <summary>Each cause's level: a lockout an error, a fault a warning, the rest information.</summary>
    private static readonly IReadOnlyDictionary<PresenceCause, LogLevel> Levels =
        new Dictionary<PresenceCause, LogLevel>
        {
            [PresenceCause.HeatSensorLockedOut] = LogLevel.Error,
            [PresenceCause.HeatSensorStuckHigh] = LogLevel.Warning,
            [PresenceCause.HeatSensorLineUnreadable] = LogLevel.Warning,
            [PresenceCause.RadarSilent] = LogLevel.Warning,
            [PresenceCause.RadarFramesRefused] = LogLevel.Warning,
            [PresenceCause.RadarNoiseDetection] = LogLevel.Warning,
            [PresenceCause.RadarCrossCheckFailed] = LogLevel.Warning,
            [PresenceCause.RadarLineLost] = LogLevel.Warning,
            [PresenceCause.HeatSensorRecovered] = LogLevel.Information,
            [PresenceCause.RadarLineUnreadable] = LogLevel.Information,
            [PresenceCause.RadarLinkLost] = LogLevel.Information,
            [PresenceCause.RadarRecovered] = LogLevel.Information
        };

    /// <summary>Every cause the driver can note.</summary>
    private static IEnumerable<PresenceCause> Causes() => Enum.GetValues<PresenceCause>();

    /// <summary>A cause writes exactly one line, at the level this test's table gives it.</summary>
    [TestCaseSource(nameof(Causes))]
    public void ACause_WritesOneLineAtItsLevel(PresenceCause cause)
    {
        var logger = new RecordingLogger<PresenceLog>();

        new PresenceLog(logger).Write(new PresenceNote(DevicePart.Radar, cause));

        Assert.Multiple(() =>
        {
            Assert.That(Levels, Does.ContainKey(cause), "the test's table gives every cause a level");
            Assert.That(logger.Lines.Select(line => line.Level), Is.EqualTo(new[] { Levels.GetValueOrDefault(cause) }));
        });
    }

    /// <summary>Every cause has a line of its own, none of them empty, and no two the same.</summary>
    [Test]
    public void EachCause_HasALineOfItsOwn()
    {
        var logger = new RecordingLogger<PresenceLog>();
        var log = new PresenceLog(logger);

        foreach (var cause in Causes())
            log.Write(new PresenceNote(DevicePart.Radar, cause));

        Assert.Multiple(() =>
        {
            Assert.That(logger.Lines, Has.Count.EqualTo(Enum.GetValues<PresenceCause>().Length));
            Assert.That(logger.Lines.Select(line => line.Text), Is.Unique);
            Assert.That(logger.Lines.Select(line => line.Text), Has.None.Empty);
        });
    }

    /// <summary>
    /// The line for the heat sensor's failed read says what ends it, a health check and never a read that works again.
    /// </summary>
    [Test]
    public void TheHeatSensorsFailedRead_SaysWhatBringsTheSensorBack()
    {
        var logger = new RecordingLogger<PresenceLog>();

        new PresenceLog(logger).Write(new PresenceNote(DevicePart.HeatSensor, PresenceCause.HeatSensorLineUnreadable));

        const string words = """
            The heat sensor's line couldn't be read, so the heat sensor is left out until a health check finds it ok.
            """;
        Assert.That(logger.Lines.Select(line => line.Text), Is.EqualTo(new[] { words }));
    }

    /// <summary>A note's failure is on its line, on one clean line, after the cause's own words.</summary>
    [Test]
    public void ANotesFailure_IsOnItsLine_Cleaned()
    {
        var logger = new RecordingLogger<PresenceLog>();
        var alone = new RecordingLogger<PresenceLog>();
        var failure = new IOException("pin\nbusy");

        new PresenceLog(logger).Write(new PresenceNote(DevicePart.HeatSensor,
            PresenceCause.HeatSensorLineUnreadable, failure));
        new PresenceLog(alone).Write(new PresenceNote(DevicePart.HeatSensor, PresenceCause.HeatSensorLineUnreadable));

        Assert.That(logger.Lines.Select(line => line.Text), Has.Exactly(1)
            .StartsWith(alone.Lines.Select(line => line.Text).FirstOrDefault() ?? "no line alone")
            .And.Contain("pin").And.Contain("busy").And.Not.Contain("\n"));
    }
}

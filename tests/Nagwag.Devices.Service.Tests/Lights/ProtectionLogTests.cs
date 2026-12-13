using Microsoft.Extensions.Logging;
using Nagwag.Devices.Drivers.InfraredLights.Notes;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Lights;

/// <summary>
/// The lights' notes on the device's log: one line for each, in the program's own words, at its level, with a failure
/// the note carries on the same line, cleaned.
/// </summary>
public sealed class ProtectionLogTests
{
    /// <summary>Every cause writes exactly one line of its own, none of them empty, and no two the same.</summary>
    [Test]
    public void EachCause_WritesOneLineOfItsOwn()
    {
        var logger = new RecordingLogger<ProtectionLog>();
        var log = new ProtectionLog(logger);

        foreach (var cause in Enum.GetValues<ProtectionCause>())
            log.Write(new ProtectionNote(cause));

        Assert.Multiple(() =>
        {
            Assert.That(logger.Lines, Has.Count.EqualTo(Enum.GetValues<ProtectionCause>().Length));
            Assert.That(logger.Lines.Select(line => line.Text), Is.Unique);
            Assert.That(logger.Lines.Select(line => line.Text), Has.None.Empty);
        });
    }

    /// <summary>A lockout is an error, a trip or a hold a warning, and a recommissioning information.</summary>
    [TestCase(ProtectionCause.InterruptedSession, LogLevel.Error)]
    [TestCase(ProtectionCause.SaveFailed, LogLevel.Error)]
    [TestCase(ProtectionCause.LitWhileOff, LogLevel.Error)]
    [TestCase(ProtectionCause.HeatTrip, LogLevel.Warning)]
    [TestCase(ProtectionCause.AmbientHold, LogLevel.Warning)]
    [TestCase(ProtectionCause.CurrentUnmeasured, LogLevel.Warning)]
    [TestCase(ProtectionCause.RecommissioningUncertain, LogLevel.Warning)]
    [TestCase(ProtectionCause.Recommissioned, LogLevel.Information)]
    [TestCase(ProtectionCause.Installed, LogLevel.Information)]
    [TestCase(ProtectionCause.InhibitFailed, LogLevel.Error)]
    public void ACause_IsWrittenAtItsLevel(ProtectionCause cause, LogLevel level)
    {
        var logger = new RecordingLogger<ProtectionLog>();

        new ProtectionLog(logger).Write(new ProtectionNote(cause));

        Assert.That(logger.Lines.Single().Level, Is.EqualTo(level));
    }

    /// <summary>A note's failure is on its line, on one clean line.</summary>
    [Test]
    public void ANotesFailure_IsOnItsLine_Cleaned()
    {
        var logger = new RecordingLogger<ProtectionLog>();
        var failure = new IOException("disk\nfull");

        new ProtectionLog(logger).Write(new ProtectionNote(ProtectionCause.SaveFailed, failure));

        Assert.That(logger.Lines.Single().Text, Does.Contain("disk").And.Contain("full").And.Not.Contain("\n"));
    }
}

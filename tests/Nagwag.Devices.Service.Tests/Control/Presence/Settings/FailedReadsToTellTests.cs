using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.State;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Presence.Settings;

/// <summary>
/// How many reads of the sensors in a row must fail before the Eye says so is a setting: never more than it always was,
/// and fewer where a person wants to hear it sooner.
/// </summary>
public sealed class FailedReadsToTellTests
{
    /// <summary>What a line about reads that fail or work again starts with.</summary>
    private const string Said = "Presence sampling";

    /// <summary>One reading of the sensors at the default sample period.</summary>
    private static readonly TimeSpan OneReading = new ControllerOptions().PresenceSamplePeriod;

    /// <summary>With no setting at all it is three, as it always was.</summary>
    [Test]
    public void TheDefault_IsThree() => Assert.That(new ControllerOptions().FailedReadsToTell, Is.EqualTo(3));

    /// <summary>
    /// The whole service, on reads that fault the motion sensor: one fewer than set says nothing, and at the very read
    /// it is set to, the first one too, the log says it once and the health page says the sensors aren't being read.
    /// </summary>
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public async Task ReadsThatFail_AreSaidAtTheVeryReadItIsSetTo(int reads)
    {
        using var logs = new RecordingLogs();
        var scenario = CameraScenario.Logged(
            new PretendCamera(), new PretendSpeaker(), logs, $"--Controller:FailedReadsToTell={reads}");
        await using var eye = new UncountedDrive(scenario);
        await eye.StartAsync();

        // Two good reads after them, so the last one that failed is known to be heard.
        scenario.Presence.FailWith(new PartFailedException(DevicePart.HeatSensor, PartReason.NoResponse));
        await eye.ReadForAsync(Nobody(), OneReading * (reads - 1));
        scenario.Presence.StopFailing();
        await eye.ReadForAsync(Nobody(), OneReading * 2);
        var tooSoon = LinesIn(logs);

        scenario.Presence.FailWith(new PartFailedException(DevicePart.HeatSensor, PartReason.NoResponse));
        await eye.ReadForAsync(Nobody(), OneReading * reads);
        await UntilAsync(() => LinesIn(logs).Count > tooSoon.Count, "The line of the reads that failed");
        var page = await eye.PageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(tooSoon, Is.Empty);
            Assert.That(LinesIn(logs), Has.Count.EqualTo(1));
            Assert.That(page.Monitoring.Select(fault => fault.Monitor),
                Is.EqualTo(new[] { MonitoringKind.PresenceSampling }));
            Assert.That(page.Readiness, Is.EqualTo(Readiness.Waiting));
        });
    }

    /// <summary>The lines about reads that fail or work again, so far.</summary>
    private static IReadOnlyList<string> LinesIn(RecordingLogs logs) =>
    [
        .. logs.Entries.Select(entry => entry.Text).Where(text => text.StartsWith(Said, StringComparison.Ordinal))
    ];
}

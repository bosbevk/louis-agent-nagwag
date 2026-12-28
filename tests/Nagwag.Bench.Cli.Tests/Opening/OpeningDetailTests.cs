using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Opening;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Health.Reporting.Switches;
using Nagwag.Devices.Contract.State;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Opening;

/// <summary>What the log keeps of the Eye at the chat's start, which the screen only says in short.</summary>
public sealed class OpeningDetailTests
{
    /// <summary>Every part that isn't ok or can't be seen is written with why, a pretend one too.</summary>
    [Test]
    public void TheLog_KeepsWhatTheScreenLeavesOut()
    {
        PartHealth[] parts =
            [new(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.ProtectionLockout)];
        MonitoringFault[] faults = [new(MonitoringKind.HealthCheck, [DevicePart.CameraModule])];
        var health = new HealthReply(OperatingState.Watching, Readiness.Ready, parts, null, faults,
            [DevicePart.InfraredLights], SwitchState.Off, NewestEvent: null, PiWarmth.Unread);
        var log = new KeptLog();

        OpeningDetail.Write(HealthRead.Of(health), "Not here yet: speaker.", log);

        Assert.That(log.Lines, Is.EqualTo(new[]
        {
            "At the chat's start, in full: Not here yet: speaker.",
            "The Eye at the chat's start is in watching. Not ok: infrared_lights (protection_lockout). " +
            "Can't see: camera_module (health_check_failed). Pretend: infrared_lights."
        }));
    }

    /// <summary>A health nobody could read is said on the screen, so nothing is written for it here.</summary>
    [Test]
    public void AnUnreadHealth_WritesNothing()
    {
        var log = new KeptLog();

        OpeningDetail.Write(HealthRead.Unread(new TimeoutException()), "Anything.", log);

        Assert.That(log.Lines, Is.Empty);
    }

    /// <summary>A log that keeps each line it is given.</summary>
    private sealed class KeptLog : ILogger
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
    }
}

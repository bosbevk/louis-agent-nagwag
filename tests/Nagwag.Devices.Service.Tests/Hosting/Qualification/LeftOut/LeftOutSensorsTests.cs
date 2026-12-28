using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification.LeftOut;

/// <summary>
/// Presence sensors the start went on without, over the whole service and their real driver: while they can't be read
/// the device says so and never that nobody is there, and once they read well it notices somebody again with no
/// restart.
/// </summary>
[NonParallelizable]
public sealed class LeftOutSensorsTests
{
    /// <summary>How long a call over MCP may take, in real time.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The heat sensor's first read hangs past the start's deadline while somebody stands before it. The device is in
    /// Fault, names both sensors and refuses to say who is there. The read lets go, and the camera opens an event.
    /// </summary>
    [Test]
    public async Task SensorsLateAtTheStart_NoticeSomebodyAgain_OnceTheyReadWell()
    {
        using var logs = new RecordingLogs();
        var lines = new PretendSensorLines();
        var pir = lines.Line(new PresenceWiringOptions().HeatSensorPin);
        pir.Set(true);
        pir.HoldReads();
        var builder = CompositionTests.RealPresence(lines, new PretendRadarPort(),
                "--Qualification:Deadline=00:00:00.200")
            .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)));
        await using var service = CompositionTests.Built(builder, out var server);
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        CallToolResult? refused = null;
        IReadOnlyList<PartCondition> conditions = [];

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await using var client = await InMemoryDeviceHost.ConnectAsync(server);
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Fault, "The device's Fault");
            refused = await client.CallToolAsync(DeviceTool.MotionGetPresence.Wire()).AsTask().WaitAsync(Patience);
            conditions =
            [
                .. register.Parts.Where(health => IPresenceSensor.Parts.Contains(health.Part))
                    .Select(health => health.Condition)
            ];

            pir.LetGo();
            await ControllerRig.UntilAsync(() => pir.Reads > 1, "The heat sensor's reads");
            await register.RefreshAsync(CancellationToken.None);
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Detection, "The camera's detection");
        });
        pir.LetGo();

        const string missed = "radar, heat_sensor missed its deadline of 00:00:00.2000000";
        const string words = $"""
            The qualification of {missed}, so they are unavailable until a health check
            finds them well, and the start goes on without them.
            """;
        var warnings = logs.Entries.Where(entry =>
            entry.Category == typeof(StartupQualification).FullName && entry.Text.Contains("missed its deadline"));
        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(conditions, Is.EqualTo(new[] { PartCondition.Unavailable, PartCondition.Unavailable }));
            Assert.That(refused?.IsError, Is.True);
            Assert.That(refused?.StructuredContent, Is.Null);
            Assert.That(warnings.Select(entry => (entry.Level, entry.Text)),
                Is.EqualTo(new[] { (LogLevel.Warning, words) }));
        });
    }
}

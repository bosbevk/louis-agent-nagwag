using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;

namespace Nagwag.Devices.Service.Tests.Hosting.Composition;

/// <summary>
/// How an agent gets a picture from the bench, through the camera's own states and gate: refused while it watches,
/// and let in once a real sensor's sighting has it in detection.
/// </summary>
[NonParallelizable]
public sealed class BenchPathTests
{
    /// <summary>How long a connection or a call may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>Where the wiring's own defaults put the heat sensor's line.</summary>
    private static readonly PresenceWiringOptions Wiring = new();

    /// <summary>The capture tool's name, as an agent calls it.</summary>
    private static string Capture => DeviceTool.CameraCaptureFrame.Wire();

    /// <summary>
    /// Under real presence, with its radar never heard, the heat sensor alone keeps the camera watching, where a
    /// capture is refused for its state; once the heat sensor senses someone the camera is in detection, and the same
    /// capture answers a picture's address.
    /// </summary>
    [Test]
    public async Task RealPresence_RefusesACaptureInWatching_AndLetsItInOnceThePirWakesIt()
    {
        var lines = new PretendSensorLines();
        await using var service = CompositionTests.Built(
            CompositionTests.RealPresence(lines, new PretendRadarPort()), out var server);
        var states = service.Services.GetRequiredService<CameraStates>();
        var notNow = new StateRefusedHoles(Capture, OperatingState.Watching);
        CallToolResult? refused = null;
        CallToolResult? admitted = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");
            refused = await CaptureAsync(client);

            lines.Line(Wiring.HeatSensorPin).Set(true);
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Detection, "The camera's detection");
            admitted = await CaptureAsync(client);
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(refused?.Content.OfType<TextContentBlock>().Single().Text,
                Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, notNow)));
            Assert.That(admitted?.Content.OfType<ResourceLinkBlock>().SingleOrDefault()?.Uri,
                Does.StartWith("nagwag://"));
        });
    }

    /// <summary>Asks for a picture, as an agent would; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> CaptureAsync(McpClient client) =>
        await client.CallToolAsync(Capture).AsTask().WaitAsync(Patience);
}

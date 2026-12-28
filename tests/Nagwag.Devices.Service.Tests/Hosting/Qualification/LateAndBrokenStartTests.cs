using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Hosting.Stopping;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification;

/// <summary>
/// The whole service after a start that didn't go well. A camera whose proof was late or broke is down, and one trial
/// brings it back with nobody asking. A presence sensor whose proof broke is said to be down until it reads well, so
/// its silence is never read as nobody there.
/// </summary>
[NonParallelizable]
public sealed class LateAndBrokenStartTests
{
    /// <summary>One look of the runner of the trials, and a little more.</summary>
    private static readonly TimeSpan AFewLooks = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The camera's first photo hangs past the start's deadline. While it hangs the camera is down, however long that
    /// takes, and no second photo is taken beside it. It then comes back whole and counts for nothing. Once the camera
    /// has rested, one trial brings it back.
    /// </summary>
    [Test]
    public async Task ACameraWhoseProofIsLate_IsBackByOneTrial()
    {
        await using var scenario = TrialScenario.NotStarted();
        var late = scenario.Hardware.HoldPastItsCallOff();
        await scenario.StartPastItsDeadlineAsync(late);

        await scenario.PassTimeAsync(TrialRig.Rest + AFewLooks);
        var whileItHangs = (scenario.Module.Condition, scenario.State, scenario.Hardware.StillsStarted);

        // Its end is logged once the camera has let go of it, so its rest has begun before the clock moves on.
        late.Release();
        await TrialRig.UntilAsync(() => scenario.StartLogger.Lines.Count == 2, "The late photo's end");
        await scenario.PassTimeAsync(TrialRig.Rest - AFewLooks);
        var whileItRests = (scenario.Module.Condition, scenario.State, scenario.Hardware.StillsStarted);

        await scenario.PassTimeAsync(AFewLooks + AFewLooks);

        const string part = "camera_module";
        const string missed = $"""
            The qualification of {part} missed its deadline of 00:00:17, so they are unavailable until a trial has come
            back, and the start goes on without them.
            """;
        const string ended = $"The abandoned qualification of {part} has ended in a failure, too late to count: ";
        Assert.Multiple(() =>
        {
            Assert.That(scenario.StartLogger.Lines, Has.Count.EqualTo(2));
            Assert.That(scenario.StartLogger.Lines[0], Is.EqualTo((LogLevel.Warning, missed)));
            Assert.That(scenario.StartLogger.Lines[^1].Text, Does.StartWith(ended));
            Assert.That(whileItHangs, Is.EqualTo((PartCondition.Unavailable, OperatingState.Fault, 1)), "hanging");
            Assert.That(whileItRests, Is.EqualTo((PartCondition.Unavailable, OperatingState.Fault, 1)), "resting");
        });
        await AssertIsBackAsync(scenario, stills: 2);
    }

    /// <summary>
    /// The camera's proof breaks before its first photo, with something nobody foresaw. The start goes on, the camera
    /// is down, and once it works again one trial brings it back.
    /// </summary>
    [Test]
    public async Task ACameraWhoseProofBreaks_IsBackByOneTrial()
    {
        await using var scenario = TrialScenario.NotStarted();
        await scenario.StartBrokenAsync();
        await scenario.PassTimeAsync(AFewLooks);
        var whileItBreaks = (scenario.Module, scenario.Hardware.StillsStarted);

        scenario.MendTheBreak();
        await scenario.PassTimeAsync(AFewLooks);

        Assert.That(whileItBreaks, Is.EqualTo((TrialRig.Down(PartReason.NoResponse), 0)));
        await AssertIsBackAsync(scenario, stills: 1);
    }

    /// <summary>
    /// The presence sensor's proof breaks. The camera is in Fault and names the radar and the heat sensor, and a
    /// reading is refused, never answered as nobody there. Once both read well a health check lets them back in.
    /// </summary>
    [Test]
    public async Task APresenceSensorWhoseProofBreaks_NeverSaysNobodyIsThere_AndIsBackOnceItReadsWell()
    {
        var radarDown = new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse);
        var heatDown = new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.NoResponse);
        var sensor = new HeldSensor { BreaksWith = new InvalidOperationException("nobody foresaw this") };
        sensor.Answer(radarDown);
        sensor.Answer(heatDown);
        await using var device = await InMemoryDeviceHost.StartAsync(parts => CompleteCamera
            .Give(parts, new PretendCamera())
            .WithPresenceSensor(_ => sensor)
            .WithPresenceLines(() => new PretendSensorLines())
            .WithRadarPort(_ => new PretendRadarPort()));
        var states = device.Services.GetRequiredService<CameraStates>();
        var register = device.Services.GetRequiredService<HealthRegister>();
        await TrialRig.UntilAsync(() => states.Current == OperatingState.Fault, "The device's Fault");

        await register.RefreshAsync(CancellationToken.None);
        var refused = await AskWhoIsThereAsync(device);
        var said = string.Concat(refused.Content.OfType<TextContentBlock>().Select(block => block.Text));
        var down = register.Parts.Where(health => health.Condition == PartCondition.Unavailable).ToList();
        var stateWhileDown = states.Current;

        sensor.Answer(PartHealth.Ok(DevicePart.Radar));
        sensor.Answer(PartHealth.Ok(DevicePart.HeatSensor));
        await register.RefreshAsync(CancellationToken.None);
        await TrialRig.UntilAsync(() => states.Current == OperatingState.Watching, "The device's return");
        var answered = await AskWhoIsThereAsync(device);

        Assert.Multiple(() =>
        {
            Assert.That(down, Is.EquivalentTo(new[] { radarDown, heatDown }));
            Assert.That(refused.IsError, Is.True);
            Assert.That(refused.StructuredContent, Is.Null);
            Assert.That(said, Does.Contain("radar").And.Contain("heat_sensor").And.Contain("no_response"));
            Assert.That(stateWhileDown, Is.EqualTo(OperatingState.Fault));
            Assert.That(answered.IsError, Is.Not.True);
            Assert.That(answered.StructuredContent, Is.Not.Null);
        });
    }

    /// <summary>Asks the device over MCP whether somebody is there.</summary>
    private static Task<CallToolResult> AskWhoIsThereAsync(InMemoryDeviceHost device) =>
        device.Client.CallToolAsync(DeviceTool.MotionGetPresence.Wire()).AsTask().WaitAsync(TrialRig.Patience);

    /// <summary>Fails unless the module is ok, the camera watches, and it took this many photos in all.</summary>
    private static async Task AssertIsBackAsync(TrialScenario scenario, int stills)
    {
        await TrialRig.UntilAsync(() => scenario.State == OperatingState.Watching, "The camera's return");
        Assert.Multiple(() =>
        {
            Assert.That(scenario.Module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(scenario.Hardware.StillsStarted, Is.EqualTo(stills));
        });
    }
}

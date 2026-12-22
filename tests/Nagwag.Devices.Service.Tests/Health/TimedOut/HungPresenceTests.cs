using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.HealthSettings;
using Nagwag.Devices.Service.Messages.HealthSettings.Holes;
using Nagwag.Devices.Service.Messages.PresenceSettings;
using Nagwag.Devices.Service.Messages.PresenceSettings.Holes;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Health.TimedOut;

/// <summary>
/// The whole service, as its builder puts it together, with a presence sensor that hangs deaf to its token: the
/// presence tool fails at the read's deadline and the sensors go down, while the thermal sensor, the camera and the
/// other parts' health still answer; a hung health check ends its refresh at the check's deadline; and a deadline
/// the clock can't keep stops the start, naming its setting.
/// </summary>
public class HungPresenceTests
{
    /// <summary>The presence read's deadline, the settings' default.</summary>
    private static readonly TimeSpan ReadDeadline = new PresenceOptions().ReadDeadline;

    /// <summary>The health check's deadline, the settings' default.</summary>
    private static readonly TimeSpan CheckDeadline = new HealthOptions().CheckDeadline;

    /// <summary>The smallest step the clock can take.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>A short real wait, in which a refresh that should have ended has.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(200);

    private CameraScenario _scenario = null!;

    /// <summary>A complete camera, served in memory on a clock the test moves.</summary>
    [SetUp]
    public void SetUp() => _scenario = new CameraScenario();

    /// <summary>Lets every held read and check go, then stops the service.</summary>
    [TearDown]
    public async Task TearDown()
    {
        _scenario.Presence.Reads.LetGo();
        _scenario.Presence.Checks.LetGo();
        await _scenario.DisposeAsync();
    }

    /// <summary>
    /// A presence read that hangs answers a failure at its deadline, the next is refused by the gate without reaching
    /// the sensors, and meanwhile the thermal sensor and the camera answer and a refresh answers every other part.
    /// </summary>
    [Test]
    public async Task AHungPresenceTool_FailsAtItsDeadline_AndHoldsUpNoOtherPart()
    {
        await _scenario.StartWatchingAsync();
        _scenario.Presence.Reads.Hold();

        var calling = CallAsync(DeviceTool.MotionGetPresence);
        await UntilAsync(() => _scenario.Presence.Reads.Reached == 1, "The tool's read");
        _scenario.Clock.Advance(ReadDeadline);
        var failed = await AnswerOrNothingAsync(calling);
        Assert.That(failed, Is.Not.Null, "The presence tool never answered.");
        await _scenario.UntilAsync(OperatingState.Fault);
        var refused = await CallAsync(DeviceTool.MotionGetPresence);
        var hotspots = await CallAsync(DeviceTool.ThermalGetHotspots);
        var frame = await CallAsync(DeviceTool.CameraCaptureFrame);
        var refresh = _scenario.Register.RefreshAsync(CancellationToken.None);
        var refreshed = await Task.WhenAny(refresh, Task.Delay(CameraScenario.Patience)) == refresh;

        // The timed-out read marks both sensors down, which turns the camera to Fault, so its call may be told its
        // state changed rather than that it failed: either way it fails, and at the deadline.
        var toolFailed = MessageText.Template(GateToolMessage.ToolFailed);
        var stateChanged = MessageText.Template(GateToolMessage.StateChangedDuringCall);
        Assert.Multiple(() =>
        {
            Assert.That(failed!.IsError, Is.True);
            Assert.That(TextOf(failed), Is.EqualTo(toolFailed).Or.EqualTo(stateChanged));
            Assert.That(refused.IsError, Is.True);
            Assert.That(TextOf(refused), Does.StartWith("motion_get_presence needs a part that isn't ok"));
            Assert.That(TextOf(refused), Does.Contain("driver_timed_out"));
            Assert.That(_scenario.Presence.Reads.Reached, Is.EqualTo(1));
            Assert.That(hotspots.IsError, Is.Not.True);
            Assert.That(frame.IsError, Is.Not.True);
            Assert.That(refreshed, Is.True);
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: Radar, HeatSensor"]));
        });
    }

    /// <summary>
    /// In the service as built, a presence health check that hangs ends its refresh at the check's deadline and not a
    /// tick before, the sensors unseen.
    /// </summary>
    [Test]
    public async Task AHungHealthCheck_EndsTheRefreshAtTheChecksDeadline()
    {
        await _scenario.StartWatchingAsync();
        _scenario.Presence.Checks.Hold();

        var refresh = _scenario.Register.RefreshAsync(CancellationToken.None);
        _scenario.Clock.Advance(CheckDeadline - Tick);
        await Task.Delay(Moment);
        var stillWaiting = !refresh.IsCompleted;
        _scenario.Clock.Advance(Tick);
        var ended = await Task.WhenAny(refresh, Task.Delay(CameraScenario.Patience)) == refresh;

        Assert.Multiple(() =>
        {
            Assert.That(stillWaiting, Is.True);
            Assert.That(ended, Is.True);
            Assert.That(Unseen(), Is.EqualTo((string[])["HealthCheck: Radar, HeatSensor"]));
        });
    }

    /// <summary>A presence read's deadline the clock can't make stops the start, and the refusal names it.</summary>
    [Test]
    public async Task AReadDeadlineTheClockCantMake_StopsTheStart()
    {
        var outside = new ReadDeadlineOutsideLimitsHoles(TimeSpan.Zero, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(PresenceSettingsMessage.ReadDeadlineOutsideLimits, outside);

        var failures = await RefusalsAsync("--Presence:ReadDeadline=00:00:00");

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>A health check's deadline the clock can't make stops the start, and the refusal names it.</summary>
    [Test]
    public async Task ACheckDeadlineTheClockCantMake_StopsTheStart()
    {
        var outside = new CheckDeadlineOutsideLimitsHoles(TimeSpan.Zero, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(HealthSettingsMessage.CheckDeadlineOutsideLimits, outside);

        var failures = await RefusalsAsync("--Health:CheckDeadline=00:00:00");

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>Calls a tool of the service with no arguments, as the brain would, waited for in real time.</summary>
    private Task<CallToolResult> CallAsync(DeviceTool tool) =>
        _scenario.Client.CallToolAsync(tool.Wire()).AsTask().WaitAsync(CameraScenario.Patience);

    /// <summary>What the call answered, or nothing when it didn't answer in time.</summary>
    private static async Task<CallToolResult?> AnswerOrNothingAsync(Task<CallToolResult> call)
    {
        try
        {
            return await call;
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    /// <summary>Each way of watching that fails now, as its kind and its parts in words.</summary>
    private string[] Unseen() =>
    [
        .. _scenario.Register.Report(_scenario.States.Current, []).Monitoring
            .Select(fault => $"{fault.Monitor}: {string.Join(", ", fault.Parts)}")
    ];

    /// <summary>Why the options refused the service as it started, or nothing when it started.</summary>
    private static async Task<IEnumerable<string>?> RefusalsAsync(params string[] args)
    {
        try
        {
            await using var service = CompleteCamera.Create(new PretendCamera(), args)
                .WithWebHost(web => web.UseTestServer()).Build();
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            await service.StartAsync();
            return null;
        }
        catch (OptionsValidationException refused)
        {
            return refused.Failures;
        }
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));

    /// <summary>Waits, in real time, until this holds.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(CameraScenario.Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }
}

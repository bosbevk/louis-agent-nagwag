using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Camera.Trials;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Feed;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.Tests.Camera.Trials;

/// <summary>
/// A failed camera's trial on the whole service: callers are kept out while it runs, the device goes on listening and
/// sensing beside it, and it leaves nothing behind.
/// </summary>
[NonParallelizable]
public sealed class TrialInFaultTests
{
    /// <summary>How long after a failed picture the trial is surely under way: the rest, and one look.</summary>
    private static readonly TimeSpan UntilTheTrial = TrialRig.Rest + TimeSpan.FromSeconds(1);

    /// <summary>What the trials' runner is made with, and nothing more: no picture store, no lights, no head.</summary>
    private static readonly Type[] WhatTheRunnerTakes =
    [
        typeof(IProvesAgain), typeof(CameraWork), typeof(CameraStates), typeof(PartCalls), typeof(HealthRegister),
        typeof(TrialDeadline), typeof(IOptions<RetriesOptions>), typeof(TimeProvider), typeof(StartupSignal),
        typeof(ILogger<CameraTrials>)
    ];

    /// <summary>What its deadline is made with in turn, so nothing reaches the runner through it either.</summary>
    private static readonly Type[] WhatItsDeadlineTakes =
        [typeof(bool), typeof(IOptions<CameraOptions>), typeof(IOptions<CameraFeedOptions>)];

    /// <summary>
    /// A picture asked for while a trial is under way is refused at the gate, since the module stays down until the
    /// trial has come back, even when a health check runs in between.
    /// </summary>
    [Test]
    public async Task APictureAskedDuringATrial_IsRefusedAtTheGate_AsTheModuleDown()
    {
        await using var scenario = await TrialScenario.WithAFailedPictureAsync();
        var before = scenario.Hardware.StillsStarted;

        var held = scenario.Hardware.Hold();
        await scenario.PassTimeAsync(UntilTheTrial);
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The trial's still");
        await scenario.Register.RefreshAsync(CancellationToken.None);
        var heard = await scenario.AskForAPictureAsync();

        const string needs = "camera_capture_frame needs a part that isn't ok, so nothing was asked:";
        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.EqualTo($"{needs} camera_module is unavailable, hardware_fault."));
            Assert.That(scenario.Hardware.StillsStarted, Is.EqualTo(before + 1), "the trial's still alone");
        });
        held.Release();
    }

    /// <summary>
    /// While a trial hangs, the board's alert is still heard and kept, and the radar and the heat sensor are still
    /// read, before the trial's deadline and after it.
    /// </summary>
    [Test]
    public async Task AnAlertAskedForDuringATrial_IsKept_AndPresenceIsStillSampled()
    {
        await using var scenario = await TrialScenario.WithAFailedPictureAsync();
        var held = scenario.Hardware.HoldPastItsCallOff();
        await scenario.PassTimeAsync(UntilTheTrial);
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The trial's still");

        // Before the deadline, with the clock still: the alert is heard, and Fault goes on.
        var request = AlertRequestId.New();
        scenario.Flow.Send(new FlowInput.AlertControl(request, AlertControlKind.Request));
        await TrialRig.UntilAsync(() => scenario.Ledger.Causes.Holds(request), "The alert among the open causes");
        Assert.Multiple(() =>
        {
            Assert.That(scenario.State, Is.EqualTo(OperatingState.Fault));
            Assert.That(scenario.Module, Is.EqualTo(TrialRig.Down(PartReason.HardwareFault)), "before the deadline");
        });

        // Each sample period of this must bring a reading, up to the deadline and then past it.
        await scenario.PassTimeAsync(TrialRig.Deadline);
        await TrialRig.UntilAsync(() => scenario.Module == TrialRig.Down(PartReason.DriverTimedOut), "The deadline");
        await scenario.PassTimeAsync(TimeSpan.FromSeconds(2));

        // The camera's own health check is held off too while the late still runs, so its reason stays the deadline's.
        await scenario.Register.RefreshAsync(CancellationToken.None);
        Assert.That(scenario.Module, Is.EqualTo(TrialRig.Down(PartReason.DriverTimedOut)), "after a health check");
        held.Release();
    }

    /// <summary>
    /// A picture that hangs past its deadline takes the camera's module down on the whole service, health checks and
    /// all, until a trial comes back.
    /// </summary>
    [Test]
    public async Task APicturePastItsDeadline_StaysDown_InTheWholeService()
    {
        await using var scenario = await TrialScenario.WithAWorkingCameraAsync();
        var held = scenario.Hardware.Hold();
        var asked = scenario.AskForAPictureAsync();
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The picture's still");
        await scenario.PassTimeAsync(TrialRig.Deadline);
        await asked;
        var before = scenario.Hardware.StillsStarted;

        await scenario.Register.RefreshAsync(CancellationToken.None);
        Assert.That(scenario.Module, Is.EqualTo(TrialRig.Down(PartReason.NoResponse)), "after a health check");

        await scenario.PassTimeAsync(TrialRig.Rest - TimeSpan.FromSeconds(1));
        await scenario.Register.RefreshAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(scenario.Module, Is.EqualTo(TrialRig.Down(PartReason.NoResponse)), "a second before its rest");
            Assert.That(scenario.Hardware.StillsStarted, Is.EqualTo(before));
        });

        await scenario.PassTimeAsync(TimeSpan.FromSeconds(2));
        await TrialRig.UntilAsync(() => scenario.Module.Condition == PartCondition.Ok, "The module let in again");
        Assert.That(scenario.Hardware.StillsStarted, Is.EqualTo(before + 1), "the trial's still alone");
    }

    /// <summary>
    /// The camera's first photo fails as the service starts, and so do the first two tries after it. Then the camera
    /// works, and the next try brings the whole device back to Watching, with nobody starting it again.
    /// </summary>
    [Test]
    public async Task ACameraBrokenAtTheStart_IsBackByItself_OnceItWorks()
    {
        await using var scenario = await TrialScenario.WithAFailedStartAsync();
        Assert.That(scenario.Module, Is.EqualTo(TrialRig.Down(PartReason.HardwareFault)), "after the start");

        await scenario.PassTimeAsync(UntilTheTrial + UntilTheTrial);
        await TrialRig.UntilAsync(() => scenario.Hardware.StillsStarted == 3, "The start's photo and two tries");
        Assert.That(scenario.State, Is.EqualTo(OperatingState.Fault), "while it is broken");

        scenario.Hardware.Mend();
        await scenario.PassTimeAsync(UntilTheTrial);
        await TrialRig.UntilAsync(() => scenario.State == OperatingState.Watching, "Watching again");
        Assert.That(scenario.Module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        Assert.That(scenario.Hardware.StillsStarted, Is.EqualTo(4));
    }

    /// <summary>
    /// On a busy machine the sensors' health check can take longer than many ticks of the clock the scenario moves. The
    /// scenario waits for it, so the check is never late and the sensors are still read.
    /// </summary>
    [Test]
    public async Task ACheckSlowerThanManyTicks_IsWaitedFor()
    {
        await using var scenario = await TrialScenario.WithAWorkingCameraAsync();
        var before = scenario.Presence.Checks.Reached;

        scenario.Presence.Checks.Hold();
        var passing = scenario.PassTimeAsync(UntilTheTrial + TrialRig.Deadline);
        await TrialRig.UntilAsync(() => scenario.Presence.Checks.Reached > before, "The sensors' next health check");
        await TrialRig.WaitAMomentAsync();
        scenario.Presence.Checks.LetGo();
        await passing;

        var radar = scenario.Register.Parts.Single(health => health.Part == DevicePart.Radar);
        Assert.That(radar, Is.EqualTo(PartHealth.Ok(DevicePart.Radar)));
    }

    /// <summary>
    /// A trial that came back leaves no picture, no event, no cause for an alert and no light asked on, and its runner
    /// is given nothing it could leave one with.
    /// </summary>
    [Test]
    public async Task ATrial_LeavesNothingBehind()
    {
        await using var scenario = await TrialScenario.WithAFailedPictureAsync();
        var before = scenario.Hardware.StillsStarted;

        // First, a trial's still really started and came back.
        await scenario.PassTimeAsync(UntilTheTrial);
        await TrialRig.UntilAsync(() => scenario.Module.Condition == PartCondition.Ok, "The module let in again");
        Assert.That(scenario.Hardware.StillsStarted, Is.EqualTo(before + 1));

        Assert.Multiple(() =>
        {
            Assert.That(scenario.Frames.Count, Is.Zero, "pictures kept");
            Assert.That(scenario.Ledger.Driving, Is.Null, "an event driving the camera");
            Assert.That(scenario.Ledger.Causes.Count, Is.Zero, "open causes");
            Assert.That(scenario.Lights.Asked, Is.EqualTo(new[] { "qualify", "qualified" }), "what the lights heard");
            Assert.That(TakenBy(typeof(CameraTrials)), Is.EqualTo(WhatTheRunnerTakes));
            Assert.That(TakenBy(typeof(TrialDeadline)), Is.EqualTo(WhatItsDeadlineTakes));
        });
    }

    /// <summary>What a type is made with, in order.</summary>
    private static IEnumerable<Type> TakenBy(Type made) =>
        made.GetConstructors().Single().GetParameters().Select(given => given.ParameterType);
}

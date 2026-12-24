using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.Tests.Camera.Trials;

/// <summary>
/// The trials a failed camera takes by itself: only in Fault, one job at a time with everyone else, under the
/// capture's deadline, and called off when Fault or the service ends.
/// </summary>
public sealed class CameraTrialsTests
{
    /// <summary>
    /// A camera that works again is let in again with nobody asking, after five trials that failed, each no later than
    /// the one before.
    /// </summary>
    [Test]
    public async Task AMendedCamera_IsLetInAgain_WithNobodyAsking()
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync();
        var before = rig.Hardware.StillsStarted;

        for (var trial = 1; trial <= 5; trial++)
        {
            rig.Clock.Advance(TrialRig.Rest);
            await rig.TrialsEndedAsync(trial);
            Assert.Multiple(() =>
            {
                Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before + trial));
                Assert.That(rig.Module, Is.EqualTo(TrialRig.Down(PartReason.HardwareFault)));
            });
        }

        rig.Hardware.Mend();
        rig.Clock.Advance(TrialRig.Rest + TimeSpan.FromSeconds(1));

        // The runner's own health check is the only one there is.
        await TrialRig.UntilAsync(() => rig.Module.Condition == PartCondition.Ok, "The module let in again");
        Assert.That(rig.Logger.Lines, Is.Empty);
    }

    /// <summary>A trial waits until the job under way frees the camera, and then starts at once.</summary>
    [Test]
    public async Task ATrial_WaitsForTheJobUnderWay()
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync();
        var before = rig.Hardware.StillsStarted;

        Assert.That(rig.TryTakeTheCamera(), Is.True);
        rig.Clock.Advance(TrialRig.Rest);
        Assert.That(rig.Driver.IsTrialDue, Is.True);

        // Nothing started: a short wait, in which a runner that went round the job would have taken its still.
        await rig.PassTwoLooksAsync();
        Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before));

        // It started: a bounded wait, with the clock still.
        rig.Work.Free();
        await TrialRig.UntilAsync(() => rig.Hardware.StillsStarted == before + 1, "The trial's still");
    }

    /// <summary>
    /// A picture let in just before a trial, which reaches the camera while the trial has it, hears that a picture is
    /// being taken, and starts no still of its own.
    /// </summary>
    [Test]
    public async Task APictureLetInJustBeforeATrial_HearsTheCameraIsTakingOne()
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync();
        var before = rig.Hardware.StillsStarted;

        var held = rig.Hardware.Hold();
        rig.Clock.Advance(TrialRig.Rest);
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The trial's still");
        var heard = await rig.AskForAPictureAsync();

        Assert.Multiple(() =>
        {
            Assert.That(heard, Is.EqualTo("The camera is taking a picture. Ask again once it has taken it."));
            Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before + 1), "the trial's still alone");
        });
        held.Release();
    }

    /// <summary>
    /// Outside Fault no trial is taken, however long one is due, but the runner goes on asking whether one is, and
    /// takes it once the device is in Fault.
    /// </summary>
    [TestCase(OperatingState.Boot)]
    [TestCase(OperatingState.Watching)]
    [TestCase(OperatingState.Alert)]
    public async Task OutsideFault_NoTrialIsTaken(OperatingState state)
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(state);
        await rig.StartAsync();
        var before = rig.Hardware.StillsStarted;

        // Nothing started: each look is waited for, then a short wait, in which a still would have been taken.
        rig.Clock.Advance(TrialRig.Rest);
        await rig.LookAsync();
        await rig.LookAsync();
        await TrialRig.WaitAMomentAsync();
        Assert.Multiple(() =>
        {
            Assert.That(rig.Driver.IsTrialDue, Is.True);
            Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before));
        });

        // It started: a bounded wait after the next look.
        rig.Enter(OperatingState.Fault);
        await rig.LookAsync();
        await TrialRig.UntilAsync(() => rig.Hardware.StillsStarted == before + 1, "The trial's still in Fault");
    }

    /// <summary>
    /// A trial still waiting for the camera as Fault ends is never taken: no still, no line, and the runner looks on.
    /// </summary>
    [Test]
    public async Task ATrialWhoseFaultEnds_IsCalledOff_WhileItWaitsForTheCamera()
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync();
        var before = rig.Hardware.StillsStarted;

        // The runner is seen to wait for the job, since it no longer looks.
        Assert.That(rig.TryTakeTheCamera(), Is.True);
        rig.Clock.Advance(TrialRig.Rest);
        await TrialRig.UntilAsync(() => rig.Trials.Looks > 0, "The runner's look");
        await TrialRig.WaitAMomentAsync();
        var looks = rig.Trials.Looks;
        await rig.PassTwoLooksAsync();
        Assert.That(rig.Trials.Looks, Is.EqualTo(looks), "the runner waits for the job");

        rig.EndFault();
        rig.Work.Free();

        await AssertItLooksOnWithTheModuleDownAsync(rig);
        Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before));
    }

    /// <summary>
    /// A trial's still under way as Fault ends is called off: the camera is freed, no line is written, and the runner
    /// looks on.
    /// </summary>
    [Test]
    public async Task ATrialWhoseFaultEnds_IsCalledOff_WhileItsStillIsTaken()
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync();

        var held = rig.Hardware.Hold();
        rig.Clock.Advance(TrialRig.Rest);
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The trial's still");

        rig.EndFault();
        await rig.TrialsEndedAsync(1);

        await AssertItLooksOnWithTheModuleDownAsync(rig);
    }

    /// <summary>The service's stop calls off a trial's still, and the run ends with no failure and no line.</summary>
    [Test]
    public async Task AStop_CallsOffATrial_AndEndsClean()
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync();

        var held = rig.Hardware.Hold();
        rig.Clock.Advance(TrialRig.Rest);
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The trial's still");

        await rig.Runner.StopAsync(CancellationToken.None).WaitAsync(TrialRig.Patience);

        AssertItEndedClean(rig);
    }

    /// <summary>
    /// A still that takes no notice of its call-off keeps the camera, and the run, until it has ended, so nobody else
    /// is let in while its program may still hold the camera.
    /// </summary>
    [Test]
    public async Task AStop_WaitsForAStillThatWontBeCalledOff_AndEndsClean()
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync();

        var held = rig.Hardware.HoldPastItsCallOff();
        rig.Clock.Advance(TrialRig.Rest);
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The trial's still");
        var stopping = rig.Runner.StopAsync(CancellationToken.None);

        // Nothing ended: a short wait, in which a runner let go at the cancel would have freed the camera.
        await TrialRig.WaitAMomentAsync();
        Assert.Multiple(() =>
        {
            Assert.That(stopping.IsCompleted, Is.False);
            Assert.That(rig.CameraIsFree(), Is.False);
        });

        held.Release();
        await stopping.WaitAsync(TrialRig.Patience);
        AssertItEndedClean(rig);
    }

    /// <summary>
    /// A trial that never answers frees the camera at its deadline and is asked for once: no other is due while its
    /// still runs, and the next comes only once the camera has rested after that still.
    /// </summary>
    [Test]
    public async Task ATrialThatNeverAnswers_FreesTheCamera_AndIsAskedForOnce()
    {
        using var rig = await TrialRig.BrokenAsync();
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync();
        var before = rig.Hardware.StillsStarted;

        var held = rig.Hardware.HoldPastItsCallOff();
        rig.Clock.Advance(TrialRig.Rest);
        await TrialRig.UntilAsync(() => held.Reached.IsCompleted, "The trial's still");

        // The trial's two timers, its call-off's and its watch's, must be there before the clock moves to its deadline.
        Assert.That(await rig.Clock.NextTimerMadeAsync(TrialRig.Patience), Is.True, "the trial has a deadline");
        Assert.That(await rig.Clock.NextTimerMadeAsync(TrialRig.Patience), Is.True, "the trial's deadline is watched");
        var tick = TimeSpan.FromMilliseconds(1);
        rig.Clock.Advance(TrialRig.Deadline - tick);
        await TrialRig.WaitAMomentAsync();
        Assert.That(rig.CameraIsFree(), Is.False, "a tick before the deadline");

        rig.Clock.Advance(tick);
        await TrialRig.UntilAsync(rig.CameraIsFree, "The camera freed at the deadline");
        Assert.That(rig.Module, Is.EqualTo(TrialRig.Down(PartReason.DriverTimedOut)));

        // A health check gives the first failure's own reason, and no later look puts the timeout's back.
        await rig.Register.RefreshAsync(CancellationToken.None);
        for (var look = 0; look < 10; look++)
            await rig.LookAsync();
        await TrialRig.WaitAMomentAsync();
        Assert.Multiple(() =>
        {
            Assert.That(rig.Module, Is.EqualTo(TrialRig.Down(PartReason.HardwareFault)));
            Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before + 1));
        });

        held.Fail(CameraCause.TimedOut);
        await TrialRig.UntilAsync(() => rig.Trials.Ended == 1, "The end of the late still");
        await TrialRig.WaitAMomentAsync();

        // Nothing started at 29 s: a short wait after the look. One started by 31 s: a bounded one.
        rig.Clock.Advance(TrialRig.Rest - TimeSpan.FromSeconds(2));
        await rig.LookAsync();
        await TrialRig.WaitAMomentAsync();
        Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before + 1), "29 s after the late still ended");

        rig.Clock.Advance(TimeSpan.FromSeconds(2));
        await TrialRig.UntilAsync(() => rig.Hardware.StillsStarted == before + 2, "The next trial's still");
    }

    /// <summary>
    /// A trial that breaks with no part at fault is told once in the log, frees the camera, and doesn't end the
    /// runner, which takes the next one.
    /// </summary>
    [Test]
    public async Task ATrialThatBreaks_IsLogged_AndTheServiceRunsOn()
    {
        using var rig = await TrialRig.BrokenAsync();
        var breaking = new CountedTrials(new TrialThatBreaksOnce());
        rig.Enter(OperatingState.Fault);
        await rig.StartAsync(breaking);

        var look = TimeSpan.FromSeconds(1);
        rig.Clock.Advance(look);
        await TrialRig.UntilAsync(() => rig.Logger.Lines.Count > 0, "The broken trial's line");
        await TrialRig.UntilAsync(rig.CameraIsFree, "The camera freed after the broken trial");

        rig.Clock.Advance(look);
        await TrialRig.UntilAsync(() => breaking.Ended == 2, "The next trial");

        const string why = "InvalidOperationException: nobody foresaw this";
        const string words = $"""
            A trial picture, taken to see whether the camera works again, broke with no part at fault: {why}. The camera
            stays down until a trial comes back.
            """;
        Assert.That(rig.Logger.Lines, Is.EqualTo(new[] { (LogLevel.Warning, words) }));
    }

    /// <summary>With a camera that owes no trials, the run ends by itself once the service has started.</summary>
    [Test]
    public async Task ACameraWithNothingToProve_RunsNoTrials()
    {
        using var rig = await TrialRig.BrokenAsync();
        ICamera camera = new PretendCamera();
        await rig.StartAsync(camera as IProvesAgain);

        await TrialRig.UntilAsync(() => rig.Runner.ExecuteTask is { IsCompleted: true }, "The end of the run");
        AssertItEndedClean(rig);
    }

    /// <summary>
    /// Fails unless the runner still looks, the camera is free, the module is still down and nothing was logged.
    /// </summary>
    private static async Task AssertItLooksOnWithTheModuleDownAsync(TrialRig rig)
    {
        await rig.LookAsync();
        await rig.LookAsync();
        await TrialRig.UntilAsync(rig.CameraIsFree, "The camera freed");
        await rig.Register.RefreshAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(rig.Module, Is.EqualTo(TrialRig.Down(PartReason.HardwareFault)));
            Assert.That(rig.Logger.Lines, Is.Empty);
        });
    }

    /// <summary>Fails unless the run ended with no failure, wrote no line, and left the camera free.</summary>
    private static void AssertItEndedClean(TrialRig rig) => Assert.Multiple(() =>
    {
        Assert.That(rig.Runner.ExecuteTask?.Status, Is.EqualTo(TaskStatus.RanToCompletion));
        Assert.That(rig.Logger.Lines, Is.Empty);
        Assert.That(rig.CameraIsFree(), Is.True);
    });
}

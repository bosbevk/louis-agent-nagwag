using System.Collections.Concurrent;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using Nagwag.Devices.Service.Tests.Camera;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Work;

/// <summary>
/// In Watching the controller sweeps the head across the camera's range and back, a step at a time with a dwell, and
/// whatever moves the camera on stops the turn under way where it reached, with no new one after it.
/// </summary>
public class SweepTests
{
    /// <summary>How long a test lets pass while it waits for one step of the sweep: a dwell, with room.</summary>
    private static readonly TimeSpan AStep = TimeSpan.FromSeconds(5);

    /// <summary>How long a test lets pass to show that nothing more happens.</summary>
    private static readonly TimeSpan AWhile = TimeSpan.FromSeconds(10);

    /// <summary>
    /// How long a test lets pass while a turn is held, to show nothing more happens: a second past the sweep's dwell,
    /// when its next step would come, and well short of the aim's deadline, past which the turn would time out instead.
    /// </summary>
    private static readonly TimeSpan WithinTheAimsDeadline =
        new ControllerOptions().SweepDwell + TimeSpan.FromSeconds(1);

    /// <summary>Where the sweep turns the head from straight ahead: a step at a time to 35, then back down.</summary>
    private static readonly int[] SweepStops = [5, 10, 15, 20, 25, 30, 35, 30, 25];

    /// <summary>
    /// The sweep rests where the camera faces, then turns five degrees at a time up to the range's end at 35, and
    /// back down from there.
    /// </summary>
    [Test]
    public async Task InWatching_TheHeadSweepsAStepAtATime_AndTurnsBackAtTheEnd()
    {
        await using var rig = new ControllerRig();
        await rig.StartWatchingAsync();
        List<int> faced = [];

        foreach (var degrees in SweepStops)
        {
            await rig.PassTimeUntilAsync(() => rig.Camera.Aim == new AimAngles(degrees, 0), $"A turn to {degrees}",
                AStep);
            faced.Add(rig.Camera.Aim.PanDegrees);
        }

        Assert.That(faced, Is.EqualTo(SweepStops));
    }

    /// <summary>
    /// A head that can't turn is swept across the one angle it has: every aim it hears is home, and Watching's work
    /// never fails.
    /// </summary>
    [Test]
    public async Task InWatching_AHeadThatCantTurn_IsNeverSentAwayFromHome_AndNoWorkFails()
    {
        var camera = new CameraWithReach(CameraWithReach.HomeAlone);
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();

        // Three dwells and more pass, so a step away from home would have been asked for, or failed, by now.
        await rig.PassTimeAsync(AWhile);

        Assert.Multiple(() =>
        {
            Assert.That(camera.AimsAsked, Is.Not.Empty.And.All.EqualTo(AimAngles.Home));
            Assert.That(rig.WorkLogger.Lines, Is.Empty);
            Assert.That(rig.States.Current, Is.EqualTo(Watching));
        });
    }

    /// <summary>Each step waits out the dwell first: two seconds pass between one turn and the next.</summary>
    [Test]
    public async Task EachStep_WaitsOutTheDwell()
    {
        await using var rig = new ControllerRig();
        await rig.StartWatchingAsync();

        var first = await rig.PassTimeUntilAsync(() => rig.Camera.Aim == new AimAngles(5, 0), "The first turn", AStep);
        var second =
            await rig.PassTimeUntilAsync(() => rig.Camera.Aim == new AimAngles(10, 0), "The second turn", AStep);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.InRange(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2.5)));
            Assert.That(second, Is.InRange(TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2.5)));
        });
    }

    /// <summary>
    /// Someone sensed mid-turn brings Detection, and the turn stops where it reached; Detection turns the head no
    /// more.
    /// </summary>
    [Test]
    public async Task PresenceDuringATurn_ReachesDetection_AndStopsTheTurn()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(3, 0));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The first turn", AStep);

        await rig.SenseUntilAsync(Radar(4), Detection);
        await camera.Cancelled.WaitAsync(TimeSpan.FromSeconds(10));
        await rig.PassTimeAsync(AWhile);

        Assert.Multiple(() =>
        {
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(3, 0)));
            Assert.That(camera.Asked, Is.EqualTo(1));
            Assert.That(rig.States.Current, Is.EqualTo(Detection));
        });
    }

    /// <summary>
    /// A required part lost while the head aims on both axes brings Fault, and the aim stops where it reached; Fault
    /// asks the head for nothing more.
    /// </summary>
    [Test]
    public async Task ARequiredPartLostDuringATurn_ReachesFault_AndStopsTheTurn()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(8, 4));
        camera.Place(new AimAngles(20, 10));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The home aim", AStep);

        rig.Register.MarkDown(DevicePart.Speaker, PartReason.HardwareFault);
        await rig.UntilAsync(Fault);
        await camera.Cancelled.WaitAsync(AWhile);
        camera.LetGo();
        await rig.PassTimeAsync(AWhile);

        Assert.Multiple(() =>
        {
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(8, 4)));
            Assert.That(camera.AimsAsked, Is.EqualTo(new[] { AimAngles.Home }));
        });
    }

    /// <summary>
    /// The pretend camera's head failing during the sweep marks the head down through the part's own call, with no
    /// tool called, and brings Fault; a part's fault is never counted as the work failing.
    /// </summary>
    [Test]
    public async Task TheHeadFailingDuringTheSweep_MarksItDown_AndBringsFault()
    {
        var camera = new PretendCamera();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();

        camera.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.HardwareFault));
        await rig.PassTimeUntilAsync(() => rig.States.Current == Fault, "Fault", AStep);
        // The head is marked down before the turn's failure reaches the work, so the work's own end is waited for.
        await rig.Ongoing.WaitUntilEndedAsync().WaitAsync(AWhile);

        var head = rig.Register.Parts.Single(health => health.Part == DevicePart.HeadPosition);
        Assert.Multiple(() =>
        {
            Assert.That(head.Condition, Is.EqualTo(PartCondition.Unavailable));
            Assert.That(head.Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(rig.WorkLogger.Lines, Is.Empty);
        });
    }

    /// <summary>
    /// The head failing in the middle of a two-axis aim marks it down and brings Fault, and once the camera is free
    /// again no aim is asked of the head's driver while Fault lasts.
    /// </summary>
    [Test]
    public async Task AFailedHead_GoesToFault_AndNoAimIsAskedOfItsDriver()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(8, 4));
        camera.Place(new AimAngles(20, 10));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The home aim", AStep);

        camera.FailTheAim(new PartFailedException(DevicePart.HeadPosition, PartReason.HardwareFault));
        await rig.UntilAsync(Fault);
        camera.LetGo();
        await rig.PassTimeAsync(AWhile * 3);

        var head = rig.Register.Parts.Single(health => health.Part == DevicePart.HeadPosition);
        Assert.Multiple(() =>
        {
            Assert.That(rig.States.Current, Is.EqualTo(Fault));
            Assert.That(head.Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(camera.AimsAsked, Is.EqualTo(new[] { AimAngles.Home }));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(8, 4)));
        });
    }

    /// <summary>A head already home is swept from there: the first aim the camera hears is the first step.</summary>
    [Test]
    public async Task AHeadAtHome_MakesNoAimBeforeTheFirstStep()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        camera.LetGo();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();

        await rig.PassTimeUntilAsync(() => camera.Asked >= 1, "The first aim", AStep);

        Assert.That(camera.AimsAsked[0], Is.EqualTo(new AimAngles(5, 0)));
    }

    /// <summary>A head left at pan 20 and tilt 10 is first aimed home in one call, then swept at tilt 0.</summary>
    [Test]
    public async Task AHeadLeftAway_IsAimedHomeInOneCall_ThenSweptAtTiltZero()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        camera.Place(new AimAngles(20, 10));
        camera.LetGo();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();

        await rig.PassTimeUntilAsync(() => camera.Asked >= 3, "Home and two steps", AStep * 2);

        Assert.That(camera.AimsAsked.Take(3), Is.EqualTo(new[] { AimAngles.Home, new(5, 0), new(10, 0) }));
    }

    /// <summary>
    /// Someone sensed while the head goes home brings Detection: the home aim stops where it reached, and no step of
    /// the sweep follows.
    /// </summary>
    [Test]
    public async Task PresenceDuringTheHomeAim_StopsItWhereItReached_AndNoStepFollows()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 6));
        camera.Place(new AimAngles(20, 10));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The home aim", AStep);

        await rig.SenseUntilAsync(Radar(4), Detection);
        await camera.Cancelled.WaitAsync(AWhile);
        await rig.PassTimeAsync(AWhile);

        Assert.Multiple(() =>
        {
            Assert.That(camera.AimsAsked, Is.EqualTo(new[] { AimAngles.Home }));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(12, 6)));
        });
    }

    /// <summary>
    /// A home aim that fails, with the driver knowing where it stopped, is Watching's work failing, logged once; no
    /// step of the sweep follows until the retry's home aim succeeds.
    /// </summary>
    [Test]
    public async Task AFailedHomeAim_IsWatchingsWorkFailing_AndNoStepFollowsUntilTheRetryGetsHome()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 6));
        camera.Place(new AimAngles(20, 10));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The home aim", AStep);

        camera.FailTheAim(new InvalidOperationException(FailingCamera.Error));
        await UntilAsync(() => rig.WorkLogger.Lines.Count == 1, "The failure's line");
        await rig.PassTimeUntilAsync(() => camera.Asked == 2, "The retry's home aim", AStep);
        await rig.PassTimeAsync(WithinTheAimsDeadline);
        var beforeTheRetryGotHome = camera.AimsAsked;
        camera.LetGo();
        await rig.PassTimeUntilAsync(() => camera.Asked >= 3, "The first step", AStep);

        var failed = new WorkFailedHoles(Watching, WorkFailure.CameraOperationFailed.Wire(),
            $"InvalidOperationException: {FailingCamera.Error}");
        Assert.Multiple(() =>
        {
            Assert.That(rig.WorkLogger.Lines,
                Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(ControllerMessage.WorkFailed, failed)) }));
            Assert.That(beforeTheRetryGotHome, Is.EqualTo(new[] { AimAngles.Home, AimAngles.Home }));
            Assert.That(camera.AimsAsked[2], Is.EqualTo(new AimAngles(5, 0)));
        });
    }

    /// <summary>
    /// The head losing its position during the home aim marks it down and brings Fault, with no work failure logged,
    /// and nothing more is asked of the head: no retry home and no step.
    /// </summary>
    [Test]
    public async Task PositionLostDuringTheHomeAim_MarksTheHeadDown_BringsFault_AndNothingMoreIsAsked()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 6));
        camera.Place(new AimAngles(20, 10));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The home aim", AStep);

        camera.FailTheAim(new PartFailedException(DevicePart.HeadPosition, PartReason.PositionLost));
        await rig.UntilAsync(Fault);
        // The head is marked down before the aim's failure reaches the work, so the work's own end is waited for.
        await rig.Ongoing.WaitUntilEndedAsync().WaitAsync(AWhile);
        camera.LetGo();
        await rig.PassTimeAsync(AWhile);

        var head = rig.Register.Parts.Single(health => health.Part == DevicePart.HeadPosition);
        Assert.Multiple(() =>
        {
            Assert.That(head.Reason, Is.EqualTo(PartReason.PositionLost));
            Assert.That(head.Condition, Is.Not.EqualTo(PartCondition.Ok));
            Assert.That(rig.WorkLogger.Lines, Is.Empty);
            Assert.That(camera.AimsAsked, Is.EqualTo(new[] { AimAngles.Home }));
        });
    }

    /// <summary>
    /// Watching, then Fault on the speaker, then the parts back through Boot to Watching: nothing moves in Fault or
    /// Boot, and the first move after is one aim home from where the sweep left the head, asked in Watching.
    /// </summary>
    [Test]
    public async Task AfterFaultAndBoot_TheFirstMoveIsOneAimHome()
    {
        var camera = new HeldCamera(stopsAt: AimAngles.Home);
        camera.LetGo();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Aim == new AimAngles(10, 0), "Two steps", AStep * 2);

        rig.Register.MarkDown(DevicePart.Speaker, PartReason.HardwareFault);
        await rig.UntilAsync(Fault);
        var askedIn = new ConcurrentQueue<OperatingState>();
        camera.WhenAimed = () => askedIn.Enqueue(rig.States.Current);
        var beforeFault = camera.Asked;
        await rig.PassTimeAsync(AWhile);
        var inFault = camera.Asked;
        await rig.Register.RefreshAsync(CancellationToken.None);
        await rig.UntilAsync(Watching);
        await rig.PassTimeUntilAsync(() => camera.Asked > inFault, "The first move after", AStep);

        Assert.Multiple(() =>
        {
            Assert.That(inFault, Is.EqualTo(beforeFault));
            Assert.That(camera.AimsAsked[inFault], Is.EqualTo(AimAngles.Home));
            Assert.That(askedIn.First(), Is.EqualTo(Watching));
        });
    }

    /// <summary>While the controller turns the head, a caller's pan is refused at once, hearing it turns.</summary>
    [Test]
    public async Task ACallersPan_WhileTheControllerTurns_IsRefusedAsTurning()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(3, 0));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The first turn", AStep);

        var taken = rig.Work.TryTake(CameraJob.Move(AimAxis.Pan, 20), rig.States.Ticket, CancellationToken.None,
            out var joined, out var refusal);

        var aiming = new CameraAimingHoles(5, 0);
        Assert.Multiple(() =>
        {
            Assert.That(taken, Is.False);
            Assert.That(joined, Is.Null);
            Assert.That(refusal?.Words, Is.EqualTo(MessageText.Format(CameraToolMessage.CameraAiming, aiming)));
        });
    }

    /// <summary>The controller's next turn waits while a caller's job holds the camera, and goes once freed.</summary>
    [Test]
    public async Task TheControllersNextTurn_WaitsForACallersJob()
    {
        await using var rig = new ControllerRig();
        await rig.StartWatchingAsync();
        var taken = rig.Work.TryTake(CameraJob.Capture, rig.States.Ticket, CancellationToken.None, out var joined,
            out _);
        joined?.Dispose();
        Assert.That(taken, Is.True);

        await rig.PassTimeAsync(AWhile);
        var whileHeld = rig.Camera.Aim;
        rig.Work.Free();

        await UntilAsync(() => rig.Camera.Aim == new AimAngles(5, 0), "The turn after the caller's job");
        Assert.That(whileHeld, Is.EqualTo(AimAngles.Home));
    }
}

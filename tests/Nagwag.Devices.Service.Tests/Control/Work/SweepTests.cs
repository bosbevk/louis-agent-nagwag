using Nagwag.Devices.Contract.Aim;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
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
    /// A required part lost mid-turn brings Fault, and the turn stops where it reached; Fault turns the head no more.
    /// </summary>
    [Test]
    public async Task ARequiredPartLostDuringATurn_ReachesFault_AndStopsTheTurn()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(3, 0));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The first turn", AStep);

        rig.Register.MarkDown(DevicePart.Speaker, PartReason.HardwareFault);
        await rig.UntilAsync(Fault);
        await camera.Cancelled.WaitAsync(TimeSpan.FromSeconds(10));
        await rig.PassTimeAsync(AWhile);

        Assert.Multiple(() =>
        {
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(3, 0)));
            Assert.That(camera.Asked, Is.EqualTo(1));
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

        var head = rig.Register.Parts.Single(health => health.Part == DevicePart.HeadPosition);
        Assert.Multiple(() =>
        {
            Assert.That(head.Condition, Is.EqualTo(PartCondition.Unavailable));
            Assert.That(head.Reason, Is.EqualTo(PartReason.HardwareFault));
            Assert.That(rig.Register.HeldWork, Is.Null);
            Assert.That(rig.WorkLogger.Lines, Is.Empty);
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
            Assert.That(refusal, Is.EqualTo(MessageText.Format(CameraToolMessage.CameraAiming, aiming)));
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

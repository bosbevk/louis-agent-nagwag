using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Control;
using Nagwag.Devices.Service.Messages.Control.Holes;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Tests.Control.ControllerRig;

namespace Nagwag.Devices.Service.Tests.Control.Work;

/// <summary>
/// A state's work that fails with a software error is tried again after 1, 2 and 4 seconds, and, unless set to try
/// more often, after the fourth failure it is held and reported apart from the parts, never as a part's fault, until
/// the state changes. A failure from a state already left counts for nothing.
/// </summary>
public class OngoingWorkTests
{
    /// <summary>The longest a test lets pass while it waits for the next try.</summary>
    private static readonly TimeSpan ATry = TimeSpan.FromSeconds(10);

    /// <summary>The clean word of why each failure's line logs: the driver's own failure, not the wrapper.</summary>
    private const string Why = $"InvalidOperationException: {FailingCamera.Error}";

    /// <summary>The code a failed turn of the head is held with, and logged by.</summary>
    private static readonly string HeadFailed = WorkFailure.CameraOperationFailed.Wire();

    /// <summary>
    /// The sweep's first turn fails, and it is tried again three times, each after its pause and the sweep's own
    /// dwell: 3, 4 and 6 seconds apart. After the fourth failure the work is held, kept in the register with its
    /// state and why, and the camera stays in Watching with no part marked down and readiness as it was.
    /// </summary>
    [Test]
    public async Task AFailingSweep_IsTriedFourTimes_ThenHeldAndReported()
    {
        var camera = new FailingCamera();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        var before = await rig.Register.RefreshAsync(CancellationToken.None);

        await rig.PassTimeUntilAsync(() => camera.Asked == 1, "The first try", ATry);
        var second = await rig.PassTimeUntilAsync(() => camera.Asked == 2, "The second try", ATry);
        var third = await rig.PassTimeUntilAsync(() => camera.Asked == 3, "The third try", ATry);
        var fourth = await rig.PassTimeUntilAsync(() => camera.Asked == 4, "The fourth try", ATry);
        await UntilAsync(() => rig.Register.HeldWork is not null, "The held work");
        await rig.PassTimeAsync(TimeSpan.FromSeconds(30));
        var after = await rig.Register.RefreshAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(second, Is.InRange(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(3.5)));
            Assert.That(third, Is.InRange(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(4.5)));
            Assert.That(fourth, Is.InRange(TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(6.5)));
            Assert.That(camera.Asked, Is.EqualTo(4));
            Assert.That(rig.Register.HeldWork, Is.EqualTo(new HeldWork(Watching, WorkFailure.CameraOperationFailed)));
            Assert.That(rig.States.Current, Is.EqualTo(Watching));
            Assert.That(after, Is.EqualTo(before));
            Assert.That(rig.Register.Parts.Select(health => health.Condition),
                Has.None.EqualTo(PartCondition.Unavailable));
            Assert.That(rig.Logger.Lines, Does.Contain((LogLevel.Error, HeldLine(Watching))));
        });
    }

    /// <summary>
    /// With four tries again in place of three, the fourth failure only rests the work, as long as the third did, and
    /// the fifth holds it, saying how often it failed.
    /// </summary>
    [Test]
    public async Task Work_WithFourTriesAgain_IsHeldAfterTheFifthFailure()
    {
        var camera = new FailingCamera();
        await using var rig = new ControllerRig(camera, new RetriesOptions { WorkTriesAgain = 4 });
        await rig.StartWatchingAsync();

        await rig.PassTimeUntilAsync(() => camera.Asked == 4, "The fourth try", TimeSpan.FromSeconds(30));
        var fifth = await rig.PassTimeUntilAsync(() => camera.Asked == 5, "The fifth try", ATry);
        await UntilAsync(() => rig.Register.HeldWork is not null, "The held work");
        await rig.PassTimeAsync(TimeSpan.FromSeconds(30));

        Assert.Multiple(() =>
        {
            Assert.That(fifth, Is.InRange(TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(6.5)));
            Assert.That(camera.Asked, Is.EqualTo(5));
            Assert.That(rig.Logger.Lines.Single(line => line.Level == LogLevel.Error).Text,
                Does.StartWith("The camera's own work in Watching failed 5 times (camera_operation_failed),"));
        });
    }

    /// <summary>Each failure is logged as a warning, with the state and why.</summary>
    [Test]
    public async Task EachFailure_IsLoggedAsAWarning()
    {
        var camera = new FailingCamera();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();

        await rig.PassTimeUntilAsync(() => camera.Asked == 1, "The first try", ATry);
        await UntilAsync(() => rig.WorkLogger.Lines.Count == 1, "The failure's line");

        var failed = new WorkFailedHoles(Watching, HeadFailed, Why);
        Assert.That(rig.WorkLogger.Lines,
            Is.EqualTo(new[] { (LogLevel.Warning, MessageText.Format(ControllerMessage.WorkFailed, failed)) }));
    }

    /// <summary>A change during a retry's pause cancels the retry: the work is never tried again, nor held.</summary>
    [Test]
    public async Task AChangeDuringARetrysPause_CancelsTheRetry_AndHoldsNothing()
    {
        var camera = new FailingCamera();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Asked == 1, "The first try", ATry);

        await rig.SenseUntilAsync(Radar(4), Detection);
        await rig.PassTimeAsync(TimeSpan.FromSeconds(30));

        Assert.Multiple(() =>
        {
            Assert.That(camera.Asked, Is.EqualTo(1));
            Assert.That(rig.Register.HeldWork, Is.Null);
        });
    }

    /// <summary>The next change of state forgets the held work, since the new state's work starts afresh.</summary>
    [Test]
    public async Task HeldWork_IsForgotten_AtTheNextChangeOfState()
    {
        var camera = new FailingCamera();
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => rig.Register.HeldWork is not null, "The held work",
            TimeSpan.FromSeconds(60));

        await rig.SenseUntilAsync(Radar(4), Detection);

        // The state is set a moment before the held work is forgotten.
        await UntilAsync(() => rig.Register.HeldWork is null, "The held work forgotten");
    }

    /// <summary>
    /// A turn that fails as the change to Detection stops it reports a failure from a state already left: it is
    /// dropped, never retried and never held.
    /// </summary>
    [Test]
    public async Task AFailureAsItsStateEnds_IsDropped_AndNeitherRetriedNorHeld()
    {
        var camera = new FailingCamera(failsAsStopped: true);
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Asked == 1, "The first try", ATry);
        var inWatching = rig.States.Ticket.Generation;

        await rig.SenseUntilAsync(Radar(4), Detection);
        await UntilAsync(() => rig.Logger.Lines.Contains((LogLevel.Debug, DroppedLine(inWatching))), "The drop");
        await rig.PassTimeAsync(TimeSpan.FromSeconds(30));

        Assert.Multiple(() =>
        {
            Assert.That(camera.Asked, Is.EqualTo(1));
            Assert.That(rig.Register.HeldWork, Is.Null);
            Assert.That(rig.States.Current, Is.EqualTo(Detection));
        });
    }

    /// <summary>
    /// A turn of the controller's own that runs past the aim's deadline marks the head down as driver_timed_out, which
    /// brings Fault, and is no failure of the work: nothing is logged as one.
    /// </summary>
    [Test]
    public async Task AControllerTurnPastItsDeadline_MarksTheHeadDown_WithNoWorkFailure()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 6));
        camera.Place(new AimAngles(20, 10));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        await rig.PassTimeUntilAsync(() => camera.Turning.IsCompleted, "The home aim", ATry);

        await rig.PassTimeUntilAsync(Fault, new CameraOptions().AimDeadline * 2);
        // The head is marked down before the turn's failure reaches the work, so the work's own end is waited for.
        await rig.Ongoing.WaitUntilEndedAsync().WaitAsync(ATry);
        var head = rig.Register.Parts.Single(health => health.Part == DevicePart.HeadPosition);

        Assert.Multiple(() =>
        {
            Assert.That(head, Is.EqualTo(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable,
                PartReason.DriverTimedOut)));
            Assert.That(rig.WorkLogger.Lines, Is.Empty);
            Assert.That(rig.States.Current, Is.EqualTo(Fault));
        });
    }

    /// <summary>
    /// A head whose turns fail with a fault named for another part, the radar, has broken its word, so the sweep
    /// fails as the head's turn: it is tried four times and then held, and no part is marked down.
    /// </summary>
    [Test]
    public async Task AFaultForAnotherPart_FailsTheSweep_UntilItIsHeld()
    {
        var camera = new FailingCamera(failure: () => new PartFailedException(DevicePart.Radar, PartReason.NoResponse));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();

        await rig.PassTimeUntilAsync(() => camera.Asked == 4, "The fourth try", TimeSpan.FromSeconds(30));
        await UntilAsync(() => rig.Register.HeldWork is not null, "The held work");

        Assert.Multiple(() =>
        {
            Assert.That(rig.Register.HeldWork, Is.EqualTo(new HeldWork(Watching, WorkFailure.CameraOperationFailed)));
            Assert.That(rig.Register.Parts.Select(health => health.Condition),
                Has.None.EqualTo(PartCondition.Unavailable));
            Assert.That(rig.WorkLogger.Lines.Select(line => line.Level),
                Is.EqualTo(Enumerable.Repeat(LogLevel.Warning, 4)));
        });
    }

    /// <summary>
    /// A failure whose message breaks lines and carries terminal controls is logged as one clean line each time it
    /// fails, with its code, and the held work's line carries the code alone, so it can never write a line of its own
    /// into the log.
    /// </summary>
    [Test]
    public async Task AFailureThatBreaksLines_IsLoggedAsOneCleanLine_WhenItFailsAndWhenItIsHeld()
    {
        var camera =
            new FailingCamera(failure: () => new InvalidOperationException("lost\r\nfail: forged\u001b[2J\u0007"));
        await using var rig = new ControllerRig(camera);
        await rig.StartWatchingAsync();
        const string clean = "InvalidOperationException: lost fail: forged [2J";

        await rig.PassTimeUntilAsync(() => camera.Asked == 4, "The fourth try", TimeSpan.FromSeconds(30));
        // The line is written a moment after the work is held.
        await UntilAsync(() => rig.Logger.Lines.Contains((LogLevel.Error, HeldLine(Watching))), "The held line");

        var failed = new WorkFailedHoles(Watching, HeadFailed, clean);
        var failedLine = (LogLevel.Warning, MessageText.Format(ControllerMessage.WorkFailed, failed));
        Assert.Multiple(() =>
        {
            Assert.That(rig.WorkLogger.Lines, Is.EqualTo(Enumerable.Repeat(failedLine, 4).ToArray()));
            Assert.That(rig.Logger.Lines, Does.Contain((LogLevel.Error, HeldLine(Watching))));
            Assert.That(rig.Logger.Lines.Concat(rig.WorkLogger.Lines).SelectMany(line => line.Text),
                Has.None.Matches<char>(char.IsControl));
        });
    }

    /// <summary>
    /// The sweep's turn home refused because its state already changed, while the old lease isn't cancelled yet, is
    /// the state's end: no warning, and nothing queued for the controller.
    /// </summary>
    [Test]
    public async Task ATurnRefusedBeforeItsLeaseEnds_IsNeitherLoggedNorQueued()
    {
        await using var rig = new ControllerRig();
        await rig.Camera.AimAtAsync(new AimAngles(10, 0), CancellationToken.None);
        using var lease = new CancellationTokenSource();
        var ticket = new StateTicket(rig.States.Ticket.Generation, Watching, NineAtNight, lease.Token, Look: 1);
        rig.States.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);
        var work = WorkOutsideTheController(rig);

        work.Start(Watching, ticket, CancellationToken.None);
        await work.WaitUntilEndedAsync().WaitAsync(ATry);
        var queued = await QueuedAsync(rig.Queue);

        Assert.Multiple(() =>
        {
            Assert.That(rig.WorkLogger.Lines, Is.Empty);
            Assert.That(queued, Is.Empty);
        });
    }

    /// <summary>
    /// On a device without motors, with neither a sweep nor a way home, no state has work: it has ended as it starts,
    /// with nothing logged and nothing queued.
    /// </summary>
    [TestCase(Watching)]
    [TestCase(Recovery)]
    public async Task WithNoHeadToTurn_NoStateHasWork(Contract.State.OperatingState state)
    {
        await using var rig = new ControllerRig();
        using var lease = new CancellationTokenSource();
        var ticket = new StateTicket(rig.States.Ticket.Generation, state, NineAtNight, lease.Token, Look: 1);
        var retries = Options.Create(new RetriesOptions());
        var work = new OngoingWork(sweep: null, recoveryReturn: null, rig.Queue, rig.Clock, retries, rig.WorkLogger);

        work.Start(state, ticket, CancellationToken.None);

        var queued = await QueuedAsync(rig.Queue);
        Assert.Multiple(() =>
        {
            Assert.That(work.WaitUntilEndedAsync().IsCompletedSuccessfully, Is.True);
            Assert.That(rig.WorkLogger.Lines, Is.Empty);
            Assert.That(queued, Is.Empty);
        });
    }

    /// <summary>
    /// The state's work a second time, over the rig's own camera, register, queue and logger, started by the test
    /// alone, so it can hand it a ticket of its own.
    /// </summary>
    private static OngoingWork WorkOutsideTheController(ControllerRig rig)
    {
        var range = Options.Create(new CameraOptions());
        var options = Options.Create(new ControllerOptions());
        var calls = new PartCalls(rig.Register, rig.Overdue, camera: null);
        var head = new HeadTurns(rig.Camera, rig.Work, calls, range);
        var sweep = new Sweep(head, options, rig.Clock);
        var recoveryReturn = new RecoveryReturn(head, options, rig.Clock);
        var retries = Options.Create(new RetriesOptions());
        return new OngoingWork(sweep, recoveryReturn, rig.Queue, rig.Clock, retries, rig.WorkLogger);
    }

    /// <summary>Whatever the queue holds, read until it has stayed empty for a moment.</summary>
    private static async Task<List<ControlInput>> QueuedAsync(ControlQueue queue)
    {
        var queued = new List<ControlInput>();
        using var moment = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        try
        {
            await foreach (var input in queue.ReadAllAsync(moment.Token))
                queued.Add(input);
        }
        // The moment ending is how the read stops, once the queue has nothing more.
        catch (OperationCanceledException) when (moment.IsCancellationRequested)
        {
        }

        return queued;
    }

    /// <summary>The line the controller logs as it holds a state's work, with the head's code.</summary>
    private static string HeldLine(Contract.State.OperatingState state)
    {
        var held = new WorkHeldHoles(state, Times: 4, HeadFailed);
        return MessageText.Format(ControllerMessage.WorkHeld, held);
    }

    /// <summary>The line the controller logs as it drops a failure from a state already left.</summary>
    private static string DroppedLine(long generation)
    {
        var dropped = new StaleInputDroppedHoles(InputKind.WorkFailed, generation, generation + 1);
        return MessageText.Format(ControllerMessage.StaleInputDropped, dropped);
    }
}

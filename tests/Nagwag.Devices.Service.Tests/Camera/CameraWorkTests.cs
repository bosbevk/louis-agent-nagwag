using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Camera;

/// <summary>
/// The camera taken under a ticket: one of the state now takes it, one from an earlier state is refused before the
/// camera is busy or not is even asked, and a state that ends stops what its ticket started.
/// </summary>
public class CameraWorkTests
{
    /// <summary>How long a test waits for what the camera does on its own, such as stopping.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The aim the controller's takes turn to: pan 10, tilt 0.</summary>
    private static readonly AimAngles Pan10 = new(10, 0);

    /// <summary>The refusal of a ticket from a state that has ended, the one a program may act on.</summary>
    private static readonly CameraWork.Refusal Stale =
        new(MessageText.Template(CameraToolMessage.StateChanged), ToolRefusal.StateChanged);

    private CameraStates _states = null!;
    private CameraWork _work = null!;

    /// <summary>The camera's work under a camera's state of its own.</summary>
    [SetUp]
    public void SetUp()
    {
        _states = new CameraStates(TimeProvider.System);
        _work = new CameraWork(_states, TimeProvider.System);
    }

    /// <summary>The state's lease goes with it.</summary>
    [TearDown]
    public void TearDown() => _states.Dispose();

    /// <summary>A ticket of the state now takes the camera, and hands back a token still running.</summary>
    [Test]
    public void ATicketOfTheStateNow_TakesTheCamera()
    {
        var taken = _work.TryTake(CameraJob.Capture, _states.Ticket, CancellationToken.None, out var joined,
            out var refusal);
        using (joined)
        {
            Assert.That(taken, Is.True);
            Assert.That(refusal, Is.Null);
            Assert.That(joined!.IsCancellationRequested, Is.False);
        }
    }

    /// <summary>The call's own cancellation reaches the token handed back.</summary>
    [Test]
    public void ACancelledCall_CancelsTheTokenHandedBack()
    {
        using var call = new CancellationTokenSource();
        _work.TryTake(CameraJob.Capture, _states.Ticket, call.Token, out var joined, out _);
        Assert.That(joined, Is.Not.Null);
        using (joined)
        {
            call.Cancel();

            Assert.That(joined!.IsCancellationRequested, Is.True);
        }
    }

    /// <summary>A ticket from before the state changed is refused, saying so, and the camera stays free.</summary>
    [Test]
    public void ATicketFromAnEarlierState_IsRefused_AndTheCameraStaysFree()
    {
        var stale = _states.Ticket;
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        var taken = _work.TryTake(CameraJob.Move(AimAxis.Pan, 10), stale, CancellationToken.None, out var joined,
            out var refusal);
        var next = _work.TryTake(CameraJob.Capture, _states.Ticket, CancellationToken.None, out var nextJoined, out _);
        nextJoined?.Dispose();

        Assert.That(taken, Is.False);
        Assert.That(joined, Is.Null);
        Assert.That(refusal, Is.EqualTo(Stale));
        Assert.That(next, Is.True);
    }

    /// <summary>A ticket from before the state changed is refused as such even while the camera is busy.</summary>
    [Test]
    public void ATicketFromAnEarlierState_WhileTheCameraIsBusy_IsRefusedAsStale()
    {
        var stale = _states.Ticket;
        TakeNow(CameraJob.Move(AimAxis.Pan, 20), out _);
        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        _work.TryTake(CameraJob.Capture, stale, CancellationToken.None, out _, out var refusal);

        Assert.That(refusal, Is.EqualTo(Stale));
    }

    /// <summary>
    /// A ticket of the state now, while a caller moves one axis, is refused naming that axis and where it is going,
    /// the tilt as much as the pan.
    /// </summary>
    [TestCase(AimAxis.Pan, "pan")]
    [TestCase(AimAxis.Tilt, "tilt")]
    public void ATicketOfTheStateNow_WhileACallerMovesAnAxis_IsRefusedNamingIt(AimAxis axis, string wire)
    {
        TakeNow(CameraJob.Move(axis, -20), out _);

        var taken = _work.TryTake(CameraJob.Capture, _states.Ticket, CancellationToken.None, out var joined,
            out var refusal);

        var turning = new CameraTurningHoles(wire, -20);
        Assert.That(taken, Is.False);
        Assert.That(joined, Is.Null);
        Assert.That(refusal, Is.EqualTo(Busy(MessageText.Format(CameraToolMessage.CameraTurning, turning))));
    }

    /// <summary>
    /// While the controller aims the whole head, a caller is refused naming both angles it is turning to.
    /// </summary>
    [Test]
    public async Task WhileTheControllerAims_ACallerIsRefusedNamingBothAngles()
    {
        using var joined = await _work.TakeWhenFreeAsync(CameraJob.AimAt(new AimAngles(20, -10)), _states.Ticket,
            CancellationToken.None);

        var taken = TakeNow(CameraJob.Move(AimAxis.Pan, 5), out var refusal);

        Assert.That(taken, Is.False);
        Assert.That(refusal, Is.EqualTo(AimingRefusal(new AimAngles(20, -10))));
    }

    /// <summary>
    /// While the controller reads the scene's light, a caller's move of either axis or its capture is refused
    /// saying the camera is judging the scene, and the same call goes ahead once the read has ended.
    /// </summary>
    [TestCase(AimAxis.Pan)]
    [TestCase(AimAxis.Tilt)]
    [TestCase(null)]
    public async Task WhileTheControllerReadsTheScene_ACallersMoveOrCaptureIsRefusedNamingTheRead(AimAxis? axis)
    {
        var call = axis is { } moved ? CameraJob.Move(moved, 5) : CameraJob.Capture;
        using var joined = await _work.TakeWhenFreeAsync(CameraJob.ReadScene, _states.Ticket, CancellationToken.None);

        var taken = TakeNow(call, out var refusal);
        _work.Free();
        var takenAfter = TakeNow(call, out _);

        Assert.That(taken, Is.False);
        Assert.That(refusal, Is.EqualTo(Busy(MessageText.Template(CameraToolMessage.CameraReadingScene))));
        Assert.That(takenAfter, Is.True);
    }

    /// <summary>Of many asking at once with a ticket of the state now, exactly one is given the camera.</summary>
    [Test]
    public async Task ManyAskingAtOnceWithATicket_ExactlyOneIsGivenTheCamera()
    {
        var ticket = _states.Ticket;
        using var start = new ManualResetEventSlim();
        var asking = Enumerable.Range(0, 50)
            .Select(asker => Task.Run(() =>
            {
                start.Wait();
                var taken = _work.TryTake(CameraJob.Capture, ticket, CancellationToken.None, out var joined, out _);
                joined?.Dispose();
                return taken;
            }))
            .ToList();

        start.Set();
        var answers = await Task.WhenAll(asking);

        Assert.That(answers.Count(taken => taken), Is.EqualTo(1));
    }

    /// <summary>
    /// A turn taken under a ticket stops where it reached when its state ends, and once freed the camera takes a job
    /// of the new state.
    /// </summary>
    [Test]
    public async Task AStateThatEnds_StopsItsTurnWhereItReached()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(12, 0));
        _work.TryTake(CameraJob.Move(AimAxis.Pan, 30), _states.Ticket, CancellationToken.None, out var joined, out _);
        Assert.That(joined, Is.Not.Null);
        var pan = camera.AimAtAsync(new AimAngles(30, 0), joined!.Token);
        await camera.Turning.WaitAsync(Patience);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        await camera.Cancelled.WaitAsync(Patience);
        Assert.That(async () => await pan, Throws.InstanceOf<OperationCanceledException>());
        Assert.That(camera.Aim, Is.EqualTo(new AimAngles(12, 0)));

        joined.Dispose();
        _work.Free();
        var next = _work.TryTake(CameraJob.Capture, _states.Ticket, CancellationToken.None, out var nextJoined, out _);
        nextJoined?.Dispose();
        Assert.That(next, Is.True);
    }

    /// <summary>
    /// While a caller holds the camera, the controller's take waits; once the caller frees it, the controller takes
    /// it, and a caller who then asks hears the camera is turning.
    /// </summary>
    [Test]
    public async Task TheControllersTake_WaitsForACallersJob_ThenTakesTheCamera()
    {
        Assert.That(TakeNow(CameraJob.Capture, out _), Is.True);

        var taking = _work.TakeWhenFreeAsync(CameraJob.AimAt(Pan10), _states.Ticket, CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(50), CancellationToken.None);
        Assert.That(taking.IsCompleted, Is.False);

        _work.Free();
        using var joined = await taking.WaitAsync(Patience);

        var asked = TakeNow(CameraJob.Capture, out var refusal);
        Assert.Multiple(() =>
        {
            Assert.That(joined.IsCancellationRequested, Is.False);
            Assert.That(asked, Is.False);
            Assert.That(refusal, Is.EqualTo(AimingRefusal(Pan10)));
        });
    }

    /// <summary>With the camera free, the controller's take goes ahead at once.</summary>
    [Test]
    public async Task TheControllersTake_OfAFreeCamera_GoesAheadAtOnce()
    {
        var taking = _work.TakeWhenFreeAsync(CameraJob.AimAt(Pan10), _states.Ticket, CancellationToken.None);

        Assert.That(taking.IsCompletedSuccessfully, Is.True);
        (await taking).Dispose();
    }

    /// <summary>
    /// A state that changes while the controller waits ends its wait as cancelled, and the camera, once freed, is
    /// never taken by it.
    /// </summary>
    [Test]
    public void AStateThatChangesWhileTheControllerWaits_EndsTheWait_AndTakesNothing()
    {
        TakeNow(CameraJob.Capture, out _);
        var taking = _work.TakeWhenFreeAsync(CameraJob.AimAt(Pan10), _states.Ticket, CancellationToken.None);

        _states.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        Assert.That(async () => await taking.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        _work.Free();
        Assert.That(TakeNow(CameraJob.Capture, out _), Is.True);
    }

    /// <summary>
    /// A service that stops while the controller waits ends the wait, even with the state's lease never cancelled,
    /// and the camera, once freed, is never taken by it.
    /// </summary>
    [Test]
    public async Task AServiceThatStopsWhileTheControllerWaits_EndsTheWait_AndTakesNothing()
    {
        using var stopping = new CancellationTokenSource();
        TakeNow(CameraJob.Capture, out _);
        var taking = _work.TakeWhenFreeAsync(CameraJob.AimAt(Pan10), _states.Ticket, stopping.Token);

        await stopping.CancelAsync();

        Assert.That(async () => await taking.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        _work.Free();
        Assert.That(TakeNow(CameraJob.Capture, out _), Is.True);
    }

    /// <summary>
    /// A caller freeing the camera just as the controller starts to wait never leaves the controller waiting for a
    /// free that already came, tried many times over.
    /// </summary>
    [Test]
    public async Task AFreeThatRacesTheControllersWait_IsNeverLost()
    {
        for (var round = 0; round < 200; round++)
        {
            TakeNow(CameraJob.Capture, out _);
            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var freeing = Task.Run(async () =>
            {
                await start.Task;
                _work.Free();
            });
            var taking = Task.Run(async () =>
            {
                await start.Task;
                return await _work.TakeWhenFreeAsync(CameraJob.AimAt(Pan10), _states.Ticket, CancellationToken.None);
            });

            start.SetResult();
            await freeing;
            (await taking.WaitAsync(Patience)).Dispose();
            _work.Free();
        }
    }

    /// <summary>A caller's take of the camera under the ticket of the state now, or why not.</summary>
    private bool TakeNow(CameraJob job, out CameraWork.Refusal? refusal)
    {
        var taken = _work.TryTake(job, _states.Ticket, CancellationToken.None, out var joined, out refusal);
        joined?.Dispose();
        return taken;
    }

    /// <summary>The refusal a caller hears while the controller aims the head at this aim.</summary>
    private static CameraWork.Refusal AimingRefusal(AimAngles aim)
    {
        var aiming = new CameraAimingHoles(aim.PanDegrees, aim.TiltDegrees);
        return Busy(MessageText.Format(CameraToolMessage.CameraAiming, aiming));
    }

    /// <summary>A refusal in these words because the camera is busy, which its code says too.</summary>
    private static CameraWork.Refusal Busy(string words) => new(words, ToolRefusal.CameraBusy);
}

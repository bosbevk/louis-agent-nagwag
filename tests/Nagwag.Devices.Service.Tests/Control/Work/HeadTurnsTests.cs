using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Control.Work.Failures;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera;
using Nagwag.Devices.Service.Tests.Tools.Fakes;
using Nagwag.Devices.Service.Tools;

namespace Nagwag.Devices.Service.Tests.Control.Work;

/// <summary>
/// The head's turn says where a failure came from: the driver's own software failure comes out wrapped as the head's,
/// carrying the driver's failure inside it, while a part's fault, and a turn stopped by its state ending or the service
/// stopping, come out as they are.
/// </summary>
public class HeadTurnsTests
{
    /// <summary>The longest a test waits for a turn to end.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The camera's pan range by default, which the controller's turns are held to.</summary>
    private static readonly AngleRange Range = new CameraOptions().Pan.ToRange();

    /// <summary>An aim moves both axes in one call: the head faces its pan and its tilt together.</summary>
    [Test]
    public async Task AnAim_MovesBothAxesInOneCall()
    {
        var camera = new PretendCamera();
        await using var rig = new ControllerRig(camera);

        var failure = await TurnFailureAsync(rig, CancellationToken.None, new AimAngles(10, -5));

        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.Null);
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(10, -5)));
        });
    }

    /// <summary>A driver's software failure comes out as the head's turn failing, the driver's own inside it.</summary>
    [Test]
    public async Task ADriversSoftwareFailure_ComesOutAsTheHeadsTurnFailing_CarryingIt()
    {
        await using var rig = new ControllerRig(new FailingCamera());

        var failure = await TurnFailureAsync(rig, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.TypeOf<HeadTurnFailedException>());
            Assert.That(failure?.InnerException, Is.TypeOf<InvalidOperationException>());
            Assert.That(failure?.InnerException?.Message, Is.EqualTo(FailingCamera.Error));
        });
    }

    /// <summary>
    /// A cancellation the driver makes of its own, such as its own deadline passing, is the head's turn failing too:
    /// nothing asked it to stop.
    /// </summary>
    [Test]
    public async Task ADriversOwnCancellation_ComesOutAsTheHeadsTurnFailing()
    {
        var camera = new FailingCamera(failure: () => new TaskCanceledException("the driver's own deadline passed"));
        await using var rig = new ControllerRig(camera);

        var failure = await TurnFailureAsync(rig, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.TypeOf<HeadTurnFailedException>());
            Assert.That(failure?.InnerException, Is.TypeOf<TaskCanceledException>());
        });
    }

    /// <summary>A part's fault comes out as itself: the head's part call has marked the part down.</summary>
    [Test]
    public async Task APartsFault_ComesOutAsItself()
    {
        var camera = new PretendCamera();
        camera.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, PartReason.PositionLost));
        await using var rig = new ControllerRig(camera);

        var failure = await TurnFailureAsync(rig, CancellationToken.None);

        var head = rig.Register.Parts.Single(health => health.Part == DevicePart.HeadPosition);
        Assert.Multiple(() =>
        {
            Assert.That(failure, Is.TypeOf<PartFailedException>());
            Assert.That(head.Condition, Is.EqualTo(PartCondition.Unavailable));
        });
    }

    /// <summary>A turn the service's stop cuts off comes out as a cancellation, never as the head failing.</summary>
    [Test]
    public async Task ATurnTheServiceStops_ComesOutAsACancellation()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(3, 0));
        await using var rig = new ControllerRig(camera);
        using var stopping = new CancellationTokenSource();

        var turn = TurnFailureAsync(rig, stopping.Token);
        await camera.Turning.WaitAsync(Patience);
        await stopping.CancelAsync();

        Assert.That(await turn, Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>A turn its state's end cuts off comes out as a cancellation, never as the head failing.</summary>
    [Test]
    public async Task ATurnItsStateEnds_ComesOutAsACancellation()
    {
        var camera = new HeldCamera(stopsAt: new AimAngles(3, 0));
        await using var rig = new ControllerRig(camera);

        var turn = TurnFailureAsync(rig, CancellationToken.None);
        await camera.Turning.WaitAsync(Patience);
        rig.States.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        Assert.That(await turn, Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// A turn one degree past the range is refused before the camera is taken, naming the angle, and the head is never
    /// asked; a turn to the range's own edge goes through.
    /// </summary>
    [Test]
    public async Task ATurnPastTheRange_IsRefused_AndTheHeadIsNeverAsked()
    {
        var camera = new PretendCamera();
        await using var rig = new ControllerRig(camera);
        var edge = Range.MaxDegrees;

        var past = await TurnFailureAsync(rig, CancellationToken.None, new AimAngles(edge + 1, 0));
        var stayed = camera.Aim;
        var atTheEdge = await TurnFailureAsync(rig, CancellationToken.None, new AimAngles(edge, 0));

        Assert.Multiple(() =>
        {
            Assert.That(past, Is.TypeOf<ArgumentOutOfRangeException>());
            Assert.That((past as ArgumentOutOfRangeException)?.ActualValue, Is.EqualTo(new AimAngles(edge + 1, 0)));
            Assert.That(stayed, Is.EqualTo(AimAngles.Home));
            Assert.That(atTheEdge, Is.Null);
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(edge, 0)));
        });
    }

    /// <summary>
    /// A turn the settings allow, on a head that can't turn, is refused as past its range, and the head is never
    /// asked.
    /// </summary>
    [Test]
    public async Task ATurnOnAHeadThatCantTurn_IsRefused_AndTheHeadIsNeverAsked()
    {
        var camera = new CameraWithReach(CameraWithReach.HomeAlone);
        await using var rig = new ControllerRig(camera);
        var aim = new AimAngles(5, 0);

        var refused = await TurnFailureAsync(rig, CancellationToken.None, aim);

        Assert.Multiple(() =>
        {
            Assert.That(new CameraOptions().Pan.ToRange().Allows(5), Is.True);
            Assert.That(refused, Is.TypeOf<ArgumentOutOfRangeException>());
            Assert.That((refused as ArgumentOutOfRangeException)?.ActualValue, Is.EqualTo(aim));
            Assert.That(camera.AimsAsked, Is.Empty);
        });
    }

    /// <summary>
    /// A tilt past the tilt's range in the settings is refused before the camera is taken, naming the aim, though the
    /// camera itself could tilt that far; the head is never asked, and the camera is free for the next job.
    /// </summary>
    [Test]
    public async Task ATiltPastTheSettingsRange_IsRefused_AndTheCameraIsNeitherTakenNorAsked()
    {
        var camera = new PretendCamera();
        await using var rig = new ControllerRig(camera);
        var narrowTilt = new CameraOptions
        {
            Tilt = new AngleRangeOptions
            {
                MinDegrees = -10,
                MaxDegrees = 10
            }
        };

        var past = await TurnFailureAsync(rig, CancellationToken.None, new AimAngles(0, 20), narrowTilt);
        var free = rig.Work.TryTake(CameraJob.Capture, rig.States.Ticket, CancellationToken.None, out var joined,
            out _);
        joined?.Dispose();

        Assert.Multiple(() =>
        {
            Assert.That(camera.Reach.Tilt.Allows(20), Is.True);
            Assert.That(past, Is.TypeOf<ArgumentOutOfRangeException>());
            Assert.That((past as ArgumentOutOfRangeException)?.ActualValue, Is.EqualTo(new AimAngles(0, 20)));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
            Assert.That(free, Is.True);
        });
    }

    /// <summary>
    /// Aims the head of the rig's camera at this aim, pan 5 and tilt 0 unless given, in the state it is in now,
    /// through its own part calls, within the given settings or the camera's default ranges, and gives back how the
    /// turn failed.
    /// </summary>
    private static async Task<Exception?> TurnFailureAsync(
        ControllerRig rig, CancellationToken stoppingToken, AimAngles? aim = null, CameraOptions? settings = null)
    {
        var calls = new PartCalls(rig.Register, rig.Overdue, camera: null);
        var head = new HeadTurns(rig.Camera, rig.Work, calls, Options.Create(settings ?? new CameraOptions()));

        // A turn that never ends times out here, and that is no answer the test asked about, so it isn't caught.
        try
        {
            await head.AimAtAsync(aim ?? new AimAngles(5, 0), rig.States.Ticket, stoppingToken).WaitAsync(Patience);
            return null;
        }
        catch (Exception failure) when (failure is not TimeoutException)
        {
            return failure;
        }
    }
}

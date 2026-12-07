using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Control.Work;
using Nagwag.Devices.Service.Control.Work.Failures;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Tools.Fakes;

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
        camera.Answer(new PartHealth(DevicePart.HeadPosition, PartCondition.Unavailable, "the encoder lost its count"));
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
        var camera = new HeldCamera(stopsAt: 3);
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
        var camera = new HeldCamera(stopsAt: 3);
        await using var rig = new ControllerRig(camera);

        var turn = TurnFailureAsync(rig, CancellationToken.None);
        await camera.Turning.WaitAsync(Patience);
        rig.States.TryChange(StateInput.PartsReady(afterFirstCheck: true), out _);

        Assert.That(await turn, Is.InstanceOf<OperationCanceledException>());
    }

    /// <summary>
    /// Turns the head of the rig's camera to 5 in the state it is in now, through its own part calls, and gives back
    /// how the turn failed.
    /// </summary>
    private static async Task<Exception?> TurnFailureAsync(ControllerRig rig, CancellationToken stoppingToken)
    {
        var calls = new PartCalls(rig.Register, NullLogger<PartCalls>.Instance);
        var head = new HeadTurns(rig.Camera, rig.Work, calls);

        // A turn that never ends times out here, and that is no answer the test asked about, so it isn't caught.
        try
        {
            await head.TurnToAsync(5, rig.States.Ticket, stoppingToken).WaitAsync(Patience);
            return null;
        }
        catch (Exception failure) when (failure is not TimeoutException)
        {
            return failure;
        }
    }
}

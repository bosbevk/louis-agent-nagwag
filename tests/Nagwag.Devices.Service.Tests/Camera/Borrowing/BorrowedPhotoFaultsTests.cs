using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Service.Tests.Camera.Trials;

namespace Nagwag.Devices.Service.Tests.Camera.Borrowing;

/// <summary>
/// A borrowed photo that goes wrong as it is called off is the camera's fault, told as every fault is, and never as
/// giving way. A trial then brings the camera back with today's settings.
/// </summary>
public sealed class BorrowedPhotoFaultsTests
{
    /// <summary>What a caller hears of a call the device failed.</summary>
    private const string TheDeviceFailed =
        "An error occurred invoking 'camera_capture_frame': " +
        "The device failed this call. Diagnostic details are recorded in the device log.";

    /// <summary>What the gate says when only the state ended the call.</summary>
    private const string TheStateChanged = "The camera's state changed while this call ran; ask again.";

    private static readonly PictureRequest Focused =
        new() { Focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) };

    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>
    /// The borrowed photo's program can't be ended, or ran out of its time just as it was called off. Both callers hear
    /// of a fault, no second program starts, and a trial thirty seconds after it is gone makes the camera well.
    /// </summary>
    [TestCase(CameraCause.Unreapable, PartReason.CannotClose)]
    [TestCase(CameraCause.TimedOut, PartReason.NoResponse)]
    public async Task ItGoesWrongAsItIsCalledOff_BothHearOfAFault(CameraCause cause, PartReason reason)
    {
        using var rig = await TrialRig.WorkingAsync();
        rig.Enter(OperatingState.Alert);
        var before = rig.Hardware.StillsStarted;
        var held = rig.Hardware.HoldPastItsCallOff();
        var borrowing = rig.CreatePictures().BorrowAsync(Focused, rig.Ticket, CancellationToken.None);
        await held.Reached.WaitAsync(TrialRig.Patience);
        var asking = rig.AskAtTheGateAsync();
        await SomebodyWaitsAsync(rig);

        held.Fail(cause);

        var failed = Assert.ThrowsAsync<PartFailedException>(() => borrowing.WaitAsync(TrialRig.Patience));
        Assert.That(failed!.Reason, Is.EqualTo(reason));
        Assert.That(await asking.WaitAsync(TrialRig.Patience), Is.EqualTo(TheDeviceFailed));
        Assert.That(rig.Module, Is.EqualTo(TrialRig.Down(reason)));
        Assert.That(rig.Hardware.StillsStarted, Is.EqualTo(before + 1), "a second program was started");
        await AssertATrialBringsItBackAsync(rig);
    }

    /// <summary>
    /// The state ends while an ordinary photo waits. When a fault of the camera brought that, its caller hears of the
    /// fault, and otherwise that the state changed and to ask again.
    /// </summary>
    [Test]
    public async Task TheStateEndsWhileOneWaits_ItHearsOfTheFaultThatBroughtIt([Values] bool isAFault)
    {
        using var rig = await TrialRig.WorkingAsync();
        rig.Enter(OperatingState.Alert);
        rig.Work.TryBorrow(rig.Ticket, CancellationToken.None, out var borrowed, out _);
        var asking = rig.AskAtTheGateAsync();
        await SomebodyWaitsAsync(rig);

        // A part is marked down before the state it brings begins.
        if (isAFault) rig.Register.MarkDown(DevicePart.CameraModule, PartReason.CannotClose);
        rig.Enter(OperatingState.Fault);

        var heard = await asking.WaitAsync(TrialRig.Patience);
        Assert.That(heard, Is.EqualTo(isAFault ? TheDeviceFailed : TheStateChanged));
        rig.Work.Free();
        borrowed!.Dispose();
    }

    /// <summary>Waits until the ordinary photo waits for the camera, as a new borrower then hears.</summary>
    private static Task SomebodyWaitsAsync(TrialRig rig) => TrialRig.UntilAsync(() =>
    {
        rig.Work.TryBorrow(rig.Ticket, CancellationToken.None, out _, out var refusal);
        return refusal!.Words.Contains("is waiting for the camera");
    }, "The ordinary photo's wait");

    /// <summary>
    /// Once the program is gone, a trial is due after thirty seconds and not a tick before, and brings the camera back
    /// with an ordinary photo's settings.
    /// </summary>
    private static async Task AssertATrialBringsItBackAsync(TrialRig rig)
    {
        Assert.That(rig.Driver.IsTrialDue, Is.False, "straight after");
        rig.Hardware.Mend();
        rig.SeeTheCameraOff();

        rig.Clock.Advance(TrialRig.Rest - Tick);
        Assert.That(rig.Driver.IsTrialDue, Is.False, "a tick before");
        rig.Clock.Advance(Tick);
        Assert.That(rig.Driver.IsTrialDue, Is.True, "after thirty seconds");

        Assert.That(await rig.Driver.TakeTrialAsync(CancellationToken.None), Is.True);
        await rig.Register.RefreshAsync(CancellationToken.None);
        Assert.That(rig.Module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        Assert.That(rig.Hardware.Requests[^1], Is.EqualTo(PictureRequest.Usual));
    }
}

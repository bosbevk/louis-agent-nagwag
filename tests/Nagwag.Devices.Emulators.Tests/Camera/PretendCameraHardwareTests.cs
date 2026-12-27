using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Emulators.Tests.Camera;

/// <summary>
/// The pretend camera hardware holds a child it couldn't end the way the real port does: from the still that failed
/// so until a test mends it, refusing every still in between. It also keeps what each still was asked for with.
/// </summary>
public sealed class PretendCameraHardwareTests
{
    /// <summary>
    /// A still that fails as unreapable, by the cause set or at a hold, leaves a child held, and the next still is
    /// refused for it with none started, until the stills are mended.
    /// </summary>
    [Test]
    public async Task AnUnreapableStill_LeavesAChildHeld_AndRefusesEveryStill_UntilMended(
        [Values] bool failedAtAHold)
    {
        var hardware = new PretendCameraHardware();
        bool atFirst = hardware.HoldsAChild;
        await FailAsUnreapableAsync(hardware, failedAtAHold);
        bool onceFailed = hardware.HoldsAChild;

        var refused = await CauseOfAsync(hardware.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));
        int startedWhileHeld = hardware.StillsStarted;
        hardware.Mend();
        var mended = await CauseOfAsync(hardware.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(atFirst, Is.False);
            Assert.That(onceFailed, Is.True);
            Assert.That(refused, Is.EqualTo(CameraCause.Unreapable));
            Assert.That(startedWhileHeld, Is.EqualTo(1));
            Assert.That(mended, Is.Null);
            Assert.That(hardware.HoldsAChild, Is.False);
        });
    }

    /// <summary>
    /// A still that finishes after its call-off gives no picture, as the real port gives none, and one that ends badly
    /// after it gives that failure. Not called off, the same still comes.
    /// </summary>
    [TestCase(true, null, null)]
    [TestCase(true, CameraCause.ExitFailed, CameraCause.ExitFailed)]
    [TestCase(false, null, null)]
    public async Task AHeldStill_IsCancelled_OnlyWhenItWasCalledOffAndFinished(bool calledOff, CameraCause? endsWith,
        CameraCause? failsAs)
    {
        var hardware = new PretendCameraHardware();
        var held = hardware.HoldPastItsCallOff();
        using var callOff = new CancellationTokenSource();
        var still = hardware.CaptureStillAsync(PictureRequest.Usual, callOff.Token);

        if (calledOff) await callOff.CancelAsync();
        if (endsWith is { } cause) held.Fail(cause);
        else held.Release();
        await Task.WhenAny(still);

        Assert.Multiple(() =>
        {
            Assert.That(still.IsCanceled, Is.EqualTo(calledOff && endsWith is null), "called off");
            Assert.That(still.IsCompletedSuccessfully, Is.EqualTo(!calledOff), "a picture came");
            Assert.That((still.Exception?.InnerException as CaptureFailedException)?.Cause, Is.EqualTo(failsAs));
        });
    }

    /// <summary>A still that fails for any other cause saw its child gone, so none is held.</summary>
    [Test]
    public async Task AStillThatFailsForAnotherCause_HoldsNoChild()
    {
        var hardware = new PretendCameraHardware();
        hardware.Fail(CameraCause.TimedOut);

        await CauseOfAsync(hardware.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.That(hardware.HoldsAChild, Is.False);
    }

    /// <summary>
    /// What each still was asked for with is kept in order, a failed one's too, and nothing is kept for a still that
    /// never started: one refused for the child held, or one already called off.
    /// </summary>
    [Test]
    public async Task WhatEachStillWasAskedForWith_IsKept_OnlyForAStillThatStarted()
    {
        PictureRequest first = new(), failing = new(), refused = new(), calledOff = new();
        var hardware = new PretendCameraHardware();

        await hardware.CaptureStillAsync(first, CancellationToken.None);
        hardware.Fail(CameraCause.Unreapable);
        await CauseOfAsync(hardware.CaptureStillAsync(failing, CancellationToken.None));
        await CauseOfAsync(hardware.CaptureStillAsync(refused, CancellationToken.None));
        hardware.Mend();
        var late = async () => await hardware.CaptureStillAsync(calledOff, new CancellationToken(canceled: true));
        await Assert.ThatAsync(late, Throws.InstanceOf<OperationCanceledException>());

        // Compared as the very objects, since two requests that ask the same are equal.
        Assert.That(hardware.Requests,
            Is.EqualTo(new[] { first, failing }).Using<PictureRequest>((kept, given) => ReferenceEquals(kept, given)));
    }

    /// <summary>
    /// The module is proved by one usual still, which fails as any other does, and a camera that keeps nothing open
    /// has nothing to close at a stop.
    /// </summary>
    [Test]
    public async Task AProof_IsOneUsualStill_AndAStopDoesNothing()
    {
        var hardware = new PretendCameraHardware();

        var proof = await hardware.ProveAsync(CancellationToken.None);
        hardware.Fail(CameraCause.ExitFailed);
        var failed = await CauseOfAsync(hardware.ProveAsync(CancellationToken.None));
        hardware.Mend();
        await hardware.StopAsync();
        var next = await CauseOfAsync(hardware.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));

        Assert.Multiple(() =>
        {
            Assert.That(proof.Jpeg, Is.Not.Empty);
            Assert.That(failed, Is.EqualTo(CameraCause.ExitFailed));
            Assert.That(next, Is.Null);
            Assert.That(hardware.Requests, Is.EqualTo(Enumerable.Repeat(PictureRequest.Usual, 3)));
        });
    }

    /// <summary>Fails one still as unreapable, by the cause set before it or by the hold it waits at.</summary>
    private static async Task FailAsUnreapableAsync(PretendCameraHardware hardware, bool atAHold)
    {
        if (!atAHold)
        {
            hardware.Fail(CameraCause.Unreapable);
            await CauseOfAsync(hardware.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None));
            return;
        }

        var held = hardware.HoldPastItsCallOff();
        var still = hardware.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);
        held.Fail(CameraCause.Unreapable);
        await CauseOfAsync(still);
    }

    /// <summary>Why this still failed, or none when it came back.</summary>
    private static async Task<CameraCause?> CauseOfAsync(Task still)
    {
        try
        {
            await still;
            return null;
        }
        catch (CaptureFailedException failed)
        {
            return failed.Cause;
        }
    }
}

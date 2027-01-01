using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Camera.Taking;

namespace Nagwag.Devices.Drivers.Camera.Holding;

/// <summary>
/// Who may hold the driver's camera open: one at a time, never while its heat keeps it closed, and not again until it
/// has rested after the last hold.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class CameraHolding(IOpensForAHolder camera, StillTaker taker, CameraModuleState state,
    PictureStamps stamps, CameraNotes notes, TimeProvider clock)
{
    private readonly Lock _gate = new();
    private HeldCamera? _held;
    private long? _heldUntil;

    /// <summary>
    /// Opens the camera and gives the hold on it once its first picture is there. A refusal by its heat is always that
    /// it may not be open, never a photo's wait, and is no failure of the module.
    /// </summary>
    public async Task<IOpenCamera> OpenAsync(SteadyMoment until, CancellationToken cancellationToken)
    {
        // The same questions a photo meets, and then the one that only an opening does.
        taker.ThrowIfDown();
        taker.Standing.ThrowIfItMayNotStayOpen();
        var left = until.FindTimeLeft(clock);
        if (left <= TimeSpan.Zero) throw new OperationCanceledException();

        // It may be open until its moment and no longer, and an opening is that already.
        using var atItsMoment = new CancellationTokenSource(left, clock);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, atItsMoment.Token);
        var hold = BeginHold();
        try
        {
            await taker.TakeAsync(calledOff => camera.OpenAsync(hold, calledOff), either.Token);
        }
        catch (Exception refused)
        {
            LetGoOf(hold);
            if (refused is CameraHeldBackException) throw CameraHeldBackException.CreateKeptClosed();
            hold.TellItsOpening();
            throw;
        }

        // The owner's time to say something begins only now, with the camera in hand.
        hold.HoldOn(until);
        if (!either.IsCancellationRequested) return hold;

        // Its picture came just as its owner left, so nobody would ever let go of it, or just as its moment did.
        await hold.LetGoAsync(LetGoWhy.Asked);
        throw new OperationCanceledException(either.Token);
    }

    /// <summary>Gives the one hold there may be, or refuses it while there is one or the camera still rests.</summary>
    private HeldCamera BeginHold()
    {
        lock (_gate)
        {
            if (_held is not null) throw new InvalidOperationException();

            var left = _heldUntil is { } since
                ? OpenCameraLimits.RestAfterAHold - clock.GetElapsedTime(since)
                : TimeSpan.Zero;
            if (left > TimeSpan.Zero) throw CameraHeldBackException.CreateTooSoon(left);

            return _held = new HeldCamera(camera, stamps, taker.KeepFailure, HearTheEnd, NoteTheOpening, clock);
        }
    }

    /// <summary>Hears that a hold has ended, notes a loss nobody else asks about, and lets the next one in.</summary>
    private void HearTheEnd(HeldCamera hold, OpenCameraEnd end)
    {
        // The heat keeps the moment it closed the camera itself, and a photo that waited was told the time from then.
        if (end.By is not OpenCameraEndedBy.Heat) state.KeepTheEndOfAHold();
        taker.NoteTrouble();
        hold.TellItsOpening();
        LetGoOf(hold);
    }

    /// <summary>Notes how an opening went.</summary>
    private void NoteTheOpening(CameraOpening opening) =>
        notes.Write(new CameraNote(DevicePart.CameraModule, CameraFinding.Opened) { Opening = opening });

    /// <summary>Lets the next hold in once the camera has rested from now on.</summary>
    private void LetGoOf(HeldCamera hold)
    {
        lock (_gate)
        {
            // One that ended while it was still being opened is let go of twice.
            if (_held != hold) return;

            (_held, _heldUntil) = (null, clock.GetTimestamp());
        }
    }
}

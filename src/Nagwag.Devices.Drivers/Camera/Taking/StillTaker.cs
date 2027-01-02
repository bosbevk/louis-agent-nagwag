using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.HeldBack;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Camera.Searching;

namespace Nagwag.Devices.Drivers.Camera.Taking;

/// <summary>
/// Everything the camera's driver asks of its port for a picture goes through here, a proof, a photo and an opening, so
/// each one asks the heat first and leaves what it showed of the module.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class StillTaker(
    ICameraHardware hardware,
    CameraHeat heat,
    CameraModuleState state,
    CameraNotes notes,
    AnotherProgramSearch search,
    CancellationToken stopping)
{
    /// <summary>How the camera stands now, by its port and its heat.</summary>
    public CameraStanding Standing => CameraStanding.ReadFrom(hardware, heat);

    /// <summary>
    /// Takes one still through the port, called off by the caller or the stop, and keeps what it shows of the module; a
    /// failure the port names reaches the caller as the module's fault. A camera that is too hot or can't be closed
    /// refuses it, and so does a slowed one when it comes too soon, which is no failure.
    /// </summary>
    public async Task<CameraStill> TakeAsync(Func<CancellationToken, Task<CameraStill>> takeAsync,
        CancellationToken cancellationToken)
    {
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Exception? refused = null;
        CameraStill still;
        bool hasCleared;
        state.Enter(ended.Task, Standing);
        try
        {
            // Asked here for every still, since a start asks nothing before it and the heat may have changed since a
            // caller or a trial was let in.
            Standing.ThrowIfItMayTakeNoStill();
            using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, stopping);
            still = await takeAsync(bounded.Token);

            // One that comes back after its call-off is thrown away before this, so what is kept here proves the
            // module, whatever ends later.
            hasCleared = state.KeepStill();
            notes.ForgetFailures();
        }
        catch (Exception refusal)
            when (refusal is CameraHeldBackException or CameraBusyException or PartFailedException
                  || PictureRequest.IsRefusedBy(refusal))
        {
            // The camera is stopped or held back by its heat, busy, can't be closed, or can't take such a picture. No
            // still was taken, so nothing is kept of it and no rest between two photos begins.
            refused = refusal;
            if (refusal is CameraHeldBackException) throw state.RefuseAfterAClosing(Standing);
            throw;
        }
        catch (CaptureFailedException failed)
        {
            KeepFailure(failed);

            // Another program's name is told in that one note, and goes no further.
            string? said = failed.Program is null ? failed.Detail : null;
            throw new PartFailedException(DevicePart.CameraModule, failed.Reason, said);
        }
        finally
        {
            state.Leave(ended.Task, refused);
            ended.SetResult();
        }

        // Told only now, so whoever reads it finds the camera proved.
        if (hasCleared) notes.Write(new CameraNote(DevicePart.CameraModule, CameraFinding.ModuleProvedAgain));
        return still;
    }

    /// <summary>Keeps this as the module's failure until a still comes back, and notes it.</summary>
    public void KeepFailure(CaptureFailedException failed)
    {
        // Kept before it is noted, so whoever reads the note finds the module down.
        state.KeepFailure(failed);
        search.HearIfItCantClose(failed);
        NoteTrouble();
        notes.WriteFailedStill(failed);
    }

    /// <summary>Notes what the port and the heat tell of now that lasts, each once.</summary>
    public void NoteTrouble() => notes.WriteTrouble(hardware.Lost, heat.IsLeftOn);

    /// <summary>
    /// Refuses whoever asks while the module is down, with all that its health says, and first notes a trouble there
    /// is.
    /// </summary>
    public void ThrowIfDown()
    {
        NoteTrouble();
        state.ThrowIfDown(Standing);
    }
}

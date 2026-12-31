using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.State;

namespace Nagwag.Devices.Service.FastPhotos.Keeping;

/// <summary>
/// Takes single photos for a watch while the camera's heat slows it, as any caller's are taken: one at a time, no
/// sooner than the camera and the callers' own pace say, and giving way when the camera is busy.
/// </summary>
internal sealed class SlowedPhotos(CameraPictures pictures, WatchPhotos photos, TimeProvider clock)
{
    /// <summary>How long it asks for none after one that failed.</summary>
    public static TimeSpan RestAfterAFailure { get; } = TimeSpan.FromSeconds(10);

    private Task _taking = Task.CompletedTask;
    private CancellationTokenSource? _calledOff;

    // Written by the photo under way as it ends, and read only once it has.
    private SteadyMoment _notBefore;

    /// <summary>
    /// Begins a photo under this ticket if one is due and none is under way. It never waits, and only the watch's loop
    /// calls it.
    /// </summary>
    public void TakeWhenDue(StateTicket ticket)
    {
        if (!_taking.IsCompleted || _notBefore.FindTimeLeft(clock) > TimeSpan.Zero) return;

        _calledOff?.Dispose();
        var calledOff = _calledOff = new CancellationTokenSource();
        _taking = Task.Run(() => TakeAsync(ticket, calledOff.Token));
    }

    /// <summary>Calls off the photo under way, if there is one.</summary>
    public void Stop() => _calledOff?.Cancel();

    /// <summary>Takes one photo and keeps it, or finds when the next may be asked for.</summary>
    private async Task TakeAsync(StateTicket ticket, CancellationToken cancellationToken)
    {
        try
        {
            switch (await pictures.TakeAsync(ticket, cancellationToken))
            {
                case CameraPictures.Taking.Taken taken:
                    photos.Keep(taken.Frame);
                    break;
                case CameraPictures.Taking.Refused { Code: ToolRefusal.TooSoon, SecondsLeft: { } left }:
                    _notBefore = SteadyMoment.After(TimeSpan.FromSeconds(left), clock);
                    break;
            }

            // A camera that was busy, or a state that has just changed, is asked again at the next look.
        }
        catch (OperationCanceledException)
        {
            // The watch or the state ended, and nobody is owed this photo.
        }
        catch (Exception)
        {
            // The call told the log and the health already. The watch's reader hears that a photo is missing.
            _notBefore = SteadyMoment.After(RestAfterAFailure, clock);
            photos.NoteMissing(1, GapReason.CameraFailed);
        }
    }
}

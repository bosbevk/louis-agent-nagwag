using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Time;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed.Holding;
using Nagwag.Devices.Drivers.Camera.Notes;

namespace Nagwag.Devices.Drivers.Camera.Holding;

/// <summary>
/// One hold on the driver's open camera: it keeps the newest pictures for its owner, closes the camera when the owner
/// lets go or falls silent, and says what ended it once the program is gone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class HeldCamera : IOpenCamera, IPictureHolder
{
    private readonly Lock _gate = new();
    private readonly Channel<CameraStill> _waiting = Channel.CreateBounded<CameraStill>(
        new BoundedChannelOptions(OpenCameraLimits.MostWaiting) { FullMode = BoundedChannelFullMode.DropOldest });
    private readonly TaskCompletionSource<OpenCameraEnd> _gone =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly IOpensForAHolder _camera;
    private readonly PictureStamps _stamps;
    private readonly Action<CaptureFailedException> _keepFailure;
    private readonly OpeningTimes _times;
    private readonly TimeProvider _clock;
    private readonly ITimer _silence;

    // What its owner, or that owner's silence, ends it for, once it does.
    private OpenCameraEndedBy? _letGoFor;

    // When it closes by itself unless its owner says more before then, or none until the owner has said anything.
    private SteadyMoment? _closesAt;

    /// <summary>
    /// A hold that isn't open yet. It tells of a camera that wouldn't close, of how its opening went, and of its own
    /// end once that has come.
    /// </summary>
    public HeldCamera(IOpensForAHolder camera, PictureStamps stamps, Action<CaptureFailedException> keepFailure,
        Action<HeldCamera, OpenCameraEnd> hearTheEnd, Action<CameraOpening> tellItsOpening, TimeProvider clock)
    {
        (_camera, _stamps, _keepFailure, _clock) = (camera, stamps, keepFailure, clock);
        _times = new OpeningTimes(tellItsOpening, clock);
        _silence = clock.CreateTimer(_ => _ = LetGoInSilenceAsync(), null, Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);
        Ended = SeeTheEndAsync(hearTheEnd);
    }

    /// <inheritdoc />
    public Task<OpenCameraEnd> Ended { get; }

    /// <inheritdoc />
    public bool HoldOn(SteadyMoment until)
    {
        lock (_gate)
        {
            if (_letGoFor is not null || _gone.Task.IsCompleted) return false;

            // A moment that has come ends it, though the timer for it is late, and no later word brings it back.
            var left = OpenCameraLimits.FindLongestUntil(until, _clock);
            if (left > TimeSpan.Zero && _closesAt?.FindTimeLeft(_clock) is not { Ticks: <= 0 })
            {
                _closesAt = SteadyMoment.After(left, _clock);
                return _silence.Change(left, Timeout.InfiniteTimeSpan);
            }

            _letGoFor = OpenCameraEndedBy.Silence;
        }

        // Not under the lock, since the camera has one of its own.
        _ = LetGoInSilenceAsync();
        return false;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CameraFrame> ReadPicturesAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var still in _waiting.Reader.ReadAllAsync(cancellationToken))
        {
            var now = _clock.GetUtcNow();
            yield return still.ToFrame(_stamps.StampOf(still, now, now));
        }
    }

    /// <inheritdoc />
    public Task<OpenCameraEnd> LetGoAsync(LetGoWhy why) =>
        CloseAsync(why is LetGoWhy.State ? OpenCameraEndedBy.State : OpenCameraEndedBy.Asked);

    /// <summary>Keeps the picture for its owner, in place of the oldest when too many wait already.</summary>
    public void Take(CameraStill still)
    {
        _waiting.Writer.TryWrite(still);
        _times.Take(still);
    }

    /// <summary>Tells how its opening went, unless that was told already.</summary>
    public void TellItsOpening() => _times.End();

    /// <summary>Hears that the camera's program is gone or can't be ended.</summary>
    public void HearTheEnd(CaptureFailedException? failure, PartReason? heat)
    {
        _waiting.Writer.TryComplete();
        _gone.TrySetResult(EndOf(failure, heat));
    }

    /// <summary>What ended it: a failure, its heat, whoever let go of it or, with none of these, the stop.</summary>
    private OpenCameraEnd EndOf(CaptureFailedException? failure, PartReason? heat)
    {
        lock (_gate)
            return (failure, heat) switch
            {
                ({ } failed, _) => new OpenCameraEnd(OpenCameraEndedBy.Lost, failed.Reason),
                (_, { } warm) => new OpenCameraEnd(OpenCameraEndedBy.Heat, warm),
                _ => new OpenCameraEnd(_letGoFor ?? OpenCameraEndedBy.Stopped)
            };
    }

    /// <summary>
    /// Closes the camera for this, unless it is being closed already, and waits for its program no longer than the
    /// limit. One that is still there then is a fault of the module.
    /// </summary>
    private async Task<OpenCameraEnd> CloseAsync(OpenCameraEndedBy by)
    {
        KeepWhy(by);
        try
        {
            var closing = _camera.CloseAsync(this);

            // It may still fail once nobody waits any more, and somebody must see that too.
            _ = closing.ContinueWith(ended => ended.Exception, TaskScheduler.Default);
            await closing.WaitAsync(OpenCameraLimits.LongestClosing, _clock);
        }
        catch (TimeoutException late)
        {
            var failed = new CaptureFailedException(CameraCause.Unreapable, null, late);
            _keepFailure(failed);
            throw new PartFailedException(DevicePart.CameraModule, failed.Reason);
        }
        catch (CaptureFailedException failed)
        {
            // The port holds that program and says so itself, for as long as it is there.
            throw new PartFailedException(DevicePart.CameraModule, failed.Reason, failed.Detail);
        }

        return await Ended;
    }

    /// <summary>Keeps what it is let go for, the first time only.</summary>
    private void KeepWhy(OpenCameraEndedBy by)
    {
        lock (_gate)
            _letGoFor ??= by;
    }

    /// <summary>Closes the camera since its owner said nothing for too long, or its moment has come.</summary>
    private async Task LetGoInSilenceAsync()
    {
        try
        {
            await CloseAsync(OpenCameraEndedBy.Silence);
        }
        catch (PartFailedException)
        {
            // Nobody waits for this one, and the module's health says already that it wouldn't close.
        }
    }

    /// <summary>Waits for the end, and gives it only once whoever is to hear of it has.</summary>
    private async Task<OpenCameraEnd> SeeTheEndAsync(Action<HeldCamera, OpenCameraEnd> hearTheEnd)
    {
        // Never on the thread that ends it, which has the camera's lock.
        var end = await _gone.Task;
        await _silence.DisposeAsync();
        hearTheEnd(this, end);
        return end;
    }
}

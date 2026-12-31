using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Emulators.Camera.Opening;

/// <summary>
/// One hold on the pretend camera: a picture every half second on its clock, each time asking the module's health
/// first, until its owner lets go or falls silent, or a test makes the module too warm or fail.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
internal sealed class PretendOpening : IOpenCamera
{
    /// <summary>How far apart its pictures are.</summary>
    private static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(500);

    private readonly Lock _gate = new();
    private readonly Channel<CameraFrame> _waiting = Channel.CreateBounded<CameraFrame>(
        new BoundedChannelOptions(OpenCameraLimits.MostWaiting) { FullMode = BoundedChannelFullMode.DropOldest });
    private readonly TaskCompletionSource<OpenCameraEnd> _ended =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Func<CameraFrame> _take;
    private readonly Func<PartHealth> _askTheModule;
    private readonly Action _hearTheEnd;
    private readonly ITimer _camera;
    private readonly ITimer _silence;
    private TaskCompletionSource<CameraFrame?> _next = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// A hold that begins now, whose pictures and module's health these give, and which says here once that it ended.
    /// </summary>
    public PretendOpening(Func<CameraFrame> take, Func<PartHealth> askTheModule, Action hearTheEnd, TimeProvider clock)
    {
        (_take, _askTheModule, _hearTheEnd) = (take, askTheModule, hearTheEnd);
        _silence = clock.CreateTimer(_ => End(new OpenCameraEnd(OpenCameraEndedBy.Silence)), null,
            Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        // Last, since its first picture needs all of the above.
        _camera = clock.CreateTimer(_ => SendNext(), null, Pace, Pace);
    }

    /// <inheritdoc />
    public Task<OpenCameraEnd> Ended => _ended.Task;

    /// <inheritdoc />
    public bool HoldOn()
    {
        lock (_gate)
            return !_ended.Task.IsCompleted &&
                   _silence.Change(OpenCameraLimits.LongestWithoutAWord, Timeout.InfiniteTimeSpan);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<CameraFrame> ReadPicturesAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var picture in _waiting.Reader.ReadAllAsync(cancellationToken)) yield return picture;
    }

    /// <inheritdoc />
    public Task<OpenCameraEnd> LetGoAsync(LetGoWhy why)
    {
        End(new OpenCameraEnd(why is LetGoWhy.State ? OpenCameraEndedBy.State : OpenCameraEndedBy.Asked));
        return Ended;
    }

    /// <summary>The next picture it takes, or none when it ends before that.</summary>
    public Task<CameraFrame?> NextAsync()
    {
        lock (_gate)
            return _next.Task;
    }

    /// <summary>
    /// Takes the picture that is due now, unless the module's health says that it may not or can't, which ends the
    /// hold.
    /// </summary>
    private void SendNext()
    {
        if (EndOf(_askTheModule()) is { } end)
        {
            End(end);
            return;
        }

        CameraFrame picture;
        try
        {
            picture = _take();
        }
        catch (Exception)
        {
            // Nobody hears what a timer throws, and it would end the whole program.
            End(new OpenCameraEnd(OpenCameraEndedBy.Lost, PartReason.HardwareFault));
            return;
        }

        lock (_gate)
        {
            if (_ended.Task.IsCompleted) return;

            _waiting.Writer.TryWrite(picture);
            _next.SetResult(picture);
            _next = new TaskCompletionSource<CameraFrame?>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    /// <summary>What this health of the module ends the hold as, or none while the camera may stay open.</summary>
    private static OpenCameraEnd? EndOf(PartHealth module) => module switch
    {
        { Reason: PartReason.Overheated or PartReason.HeatUnread } =>
            new OpenCameraEnd(OpenCameraEndedBy.Heat, module.Reason),
        { Condition: PartCondition.Unavailable } => new OpenCameraEnd(OpenCameraEndedBy.Lost, module.Reason),
        _ => null
    };

    /// <summary>Ends the hold as this, once; whatever ended it first is what it ended by.</summary>
    private void End(OpenCameraEnd end)
    {
        lock (_gate)
        {
            if (_ended.Task.IsCompleted) return;

            _camera.Dispose();
            _silence.Dispose();
            _hearTheEnd();
            _waiting.Writer.Complete();
            _next.SetResult(null);
            _ended.SetResult(end);
        }
    }
}

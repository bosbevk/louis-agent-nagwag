using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Time;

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

    /// <summary>How much too early a timer may come and still be the one that was due.</summary>
    private static readonly TimeSpan Early = Pace / 10;

    private readonly Lock _gate = new();

    /// <summary>Held while pictures are taken, since a late timer may come twice at once.</summary>
    private readonly Lock _taking = new();
    private readonly Channel<CameraFrame> _waiting = Channel.CreateBounded<CameraFrame>(
        new BoundedChannelOptions(OpenCameraLimits.MostWaiting) { FullMode = BoundedChannelFullMode.DropOldest });
    private readonly TaskCompletionSource<OpenCameraEnd> _ended =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Func<CameraFrame> _take;
    private readonly Func<PartHealth> _askTheModule;
    private readonly Action _hearTheEnd;
    private readonly ITimer _camera;
    private readonly ITimer _silence;
    private readonly TimeProvider _clock;
    private readonly long _began;
    private long _sent;
    private TaskCompletionSource<CameraFrame?> _next = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // When it closes by itself unless its owner says more before then, or none until the owner has said anything.
    private SteadyMoment? _closesAt;

    /// <summary>
    /// A hold that begins now, whose pictures and module's health these give, and which says here once that it ended.
    /// </summary>
    public PretendOpening(Func<CameraFrame> take, Func<PartHealth> askTheModule, Action hearTheEnd, TimeProvider clock)
    {
        (_take, _askTheModule, _hearTheEnd, _clock) = (take, askTheModule, hearTheEnd, clock);
        _silence = clock.CreateTimer(_ => End(new OpenCameraEnd(OpenCameraEndedBy.Silence)), null,
            Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        _began = clock.GetTimestamp();

        // Last, since its first picture needs all of the above.
        _camera = clock.CreateTimer(_ => SendDue(), null, Pace, Pace);
    }

    /// <inheritdoc />
    public Task<OpenCameraEnd> Ended => _ended.Task;

    /// <inheritdoc />
    public bool HoldOn(SteadyMoment until)
    {
        lock (_gate)
        {
            if (_ended.Task.IsCompleted) return false;

            // A moment that has come ends it, though the timer for it is late, and no later word brings it back.
            var left = OpenCameraLimits.FindLongestUntil(until, _clock);
            if (left > TimeSpan.Zero && _closesAt?.FindTimeLeft(_clock) is not { Ticks: <= 0 })
            {
                _closesAt = SteadyMoment.After(left, _clock);
                return _silence.Change(left, Timeout.InfiniteTimeSpan);
            }

            End(new OpenCameraEnd(OpenCameraEndedBy.Silence));
            return false;
        }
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
    /// Sends each picture that is due by now, with the time it was due. A camera keeps its own beat, however late a
    /// busy computer's timer is.
    /// </summary>
    private void SendDue()
    {
        lock (_taking)
        {
            var passed = _clock.GetElapsedTime(_began);
            var due = (passed + Early).Ticks / Pace.Ticks;
            // No more of them are kept, so after a long sleep the rest needn't be taken.
            _sent = Math.Max(_sent, due - OpenCameraLimits.MostWaiting);
            while (_sent < due)
            {
                _sent++;
                var late = passed - _sent * Pace;
                SendNext(late > TimeSpan.Zero ? late : TimeSpan.Zero);
            }
        }
    }

    /// <summary>
    /// Takes the next picture, unless the module's health says that it may not or can't, which ends the hold.
    /// </summary>
    /// <param name="late">How long ago it was due.</param>
    private void SendNext(TimeSpan late)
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
            if (late > TimeSpan.Zero)
                picture = new CameraFrame(picture.Jpeg.Span, picture.TakenAtUtc - late, picture.Reading);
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

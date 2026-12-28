using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Emulators.Camera;

/// <summary>
/// One open camera with no camera behind it: a picture every half second on the clock it is given, each a copy of the
/// pretend camera's first night picture with the moment it was taken, and cool. A test makes it warm, send faster, go
/// quiet, send a picture taken when it likes, too big, broken or without its time, die, or refuse to end.
/// </summary>
/// <remarks>
/// Fowler's fake, at the open camera's port: whatever reads the real feed reads this one unchanged, so each way the
/// camera's program can break is proved without a camera, which can't be told to break on time.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendCameraFeed : ICameraFeed
{
    /// <summary>How far apart its pictures are until a test says otherwise.</summary>
    private static readonly TimeSpan UsualPace = TimeSpan.FromMilliseconds(500);

    private readonly Lock _gate = new();
    private readonly Queue<(long At, double? Celsius)> _sent = [];
    private readonly byte[] _picture;
    private readonly TimeProvider _clock;
    private readonly ITimer _camera;
    private TaskCompletionSource _change = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TimeSpan _pace = UsualPace;
    private long _next;
    private double? _sensorCelsius = PretendCameraHardware.UsualCelsius;
    private int _picturesSent;
    private CameraCause? _failed;
    private bool _refusesToEnd;
    private bool _disposed;

    /// <summary>A feed of copies of this picture, its first one due half a second from now.</summary>
    internal PretendCameraFeed(TimeProvider clock, byte[] picture)
    {
        _clock = clock;
        _picture = picture;
        _next = clock.GetTimestamp() + CountOf(UsualPace);
        _camera = clock.CreateTimer(_ => SendPicture(), null, UsualPace, UsualPace);
    }

    /// <summary>How many pictures it has sent so far, whether or not anybody read them.</summary>
    public int PicturesSent
    {
        get
        {
            lock (_gate)
                return _picturesSent;
        }
    }

    /// <summary>Whether its program is still there after its close, since a test made it refuse to end.</summary>
    internal bool OutlivedItsClose
    {
        get
        {
            lock (_gate)
                return _disposed && _refusesToEnd;
        }
    }

    /// <summary>Sends a picture this often from now on, however fast that is.</summary>
    public void SendEvery(TimeSpan pace)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(pace, TimeSpan.Zero);
        lock (_gate)
        {
            _pace = pace;
            _next = _clock.GetTimestamp() + CountOf(pace);
            _camera.Change(pace, pace);
        }
    }

    /// <summary>
    /// Makes every picture it sends from now on say that the camera's chip is this warm, or say nothing of it. One that
    /// was sent before keeps its own.
    /// </summary>
    public void SetSensorCelsius(double? celsius)
    {
        lock (_gate)
            _sensorCelsius = celsius;
    }

    /// <summary>Sends nothing more from now on, though its program still runs.</summary>
    public void GoQuiet() => _camera.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

    /// <summary>
    /// Sends one more picture now, saying its sensor took it at this timestamp of the clock's, whenever that is.
    /// </summary>
    public void SendTakenAt(long timestamp)
    {
        lock (_gate)
        {
            if (_failed is not null) return;

            Send(timestamp);
        }
    }

    /// <summary>Sends a picture past the largest allowed, which ends the feed.</summary>
    public void SendOversized() => Fail(CameraCause.JpegOversized);

    /// <summary>Sends a picture that isn't whole, which ends the feed.</summary>
    public void SendBroken() => Fail(CameraCause.JpegInvalid);

    /// <summary>Sends a picture that doesn't say when it was taken, which ends the feed.</summary>
    public void SendWithoutTime() => Fail(CameraCause.TimeInvalid);

    /// <summary>Ends its program by itself, as one that crashed.</summary>
    public void Die() => Fail(CameraCause.ExitFailed);

    /// <summary>Makes its program outlive the feed's close, as one stuck in the kernel would.</summary>
    public void RefuseToEnd()
    {
        lock (_gate)
            _refusesToEnd = true;
    }

    /// <summary>Lets a program that refused to end go after all, as a stuck one may much later.</summary>
    public void EndAtLast()
    {
        lock (_gate)
            _refusesToEnd = false;
    }

    /// <inheritdoc />
    public async Task<FeedPicture> ReadAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            if (TryTake(out var change) is { } taken)
                return new FeedPicture([.. _picture], taken.At) { SensorCelsius = taken.Celsius };

            await change.WaitAsync(cancellationToken);
        }
    }

    /// <summary>Closes the feed, failing a read still waiting; a second close does nothing more.</summary>
    public async ValueTask DisposeAsync()
    {
        Close();
        await _camera.DisposeAsync();
    }

    /// <summary>
    /// Gives a read the moment of the next picture sent and how warm its chip was, or the failure after the last one;
    /// or nothing yet, with the change to wait for.
    /// </summary>
    private (long At, double? Celsius)? TryTake(out Task change)
    {
        lock (_gate)
        {
            change = _change.Task;
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_sent.TryDequeue(out var taken)) return taken;
            if (_failed is { } cause) throw new CaptureFailedException(cause);

            return null;
        }
    }

    /// <summary>Sends the picture that is due now, unless the feed has failed.</summary>
    private void SendPicture()
    {
        lock (_gate)
        {
            if (_failed is not null) return;

            // The moment it was due, not the clock's now, which a test may have moved past several pictures at once. A
            // timer of the machine's own may come a few milliseconds early, and no picture is from later than now.
            Send(Math.Min(_next, _clock.GetTimestamp()));
            _next += CountOf(_pace);
        }
    }

    /// <summary>Sends a picture taken at this timestamp, with the chip as warm as it is now, under the lock.</summary>
    private void Send(long takenAt)
    {
        _sent.Enqueue((takenAt, _sensorCelsius));
        _picturesSent++;
        Signal();
    }

    /// <summary>Ends the feed for this cause after the pictures already sent; the first cause stays.</summary>
    private void Fail(CameraCause cause)
    {
        lock (_gate)
        {
            _failed ??= cause;
            Signal();
        }
    }

    /// <summary>Marks the feed closed and wakes a read still waiting.</summary>
    private void Close()
    {
        lock (_gate)
        {
            _disposed = true;
            Signal();
        }
    }

    /// <summary>Wakes a waiting read to look again.</summary>
    private void Signal()
    {
        var changed = _change;
        _change = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        changed.TrySetResult();
    }

    /// <summary>How far the clock's timestamp moves in this time.</summary>
    private long CountOf(TimeSpan time) => (long)Math.Round(time.TotalSeconds * _clock.TimestampFrequency);
}

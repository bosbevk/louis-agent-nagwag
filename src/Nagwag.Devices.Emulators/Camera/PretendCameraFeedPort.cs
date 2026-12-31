using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Emulators.Camera;

/// <summary>
/// The open camera's port with no camera behind it: each open gives a fresh pretend feed on the clock it is given,
/// which a test can wait for by its number. A feed that refused to end keeps every later open from starting.
/// </summary>
/// <remarks>
/// Fowler's fake, at the open camera's port, so opening again after a failure is proved before the camera arrives.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: every device tool has a pretend twin, built first</seealso>
public sealed class PretendCameraFeedPort(TimeProvider clock) : ICameraFeedPort
{
    private readonly Lock _gate = new();
    private readonly List<TaskCompletionSource<PretendCameraFeed>> _feeds = [];
    private readonly List<PretendCameraFeed> _opened = [];
    private readonly Lazy<byte[]> _picture = new(PretendCameraHardware.ReadFirstPicture);

    /// <inheritdoc />
    public bool HoldsAChild
    {
        get
        {
            lock (_gate)
                return _opened.Exists(feed => feed.OutlivedItsClose);
        }
    }

    /// <summary>The feed the port gave at that open, counting from one and only the opens that worked.</summary>
    public Task<PretendCameraFeed> OpenedAsync(int number)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        lock (_gate)
            return FeedAt(number).Task;
    }

    /// <summary>Ends at once, since nobody else has a pretend camera.</summary>
    public Task EnsureVacantAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<ICameraFeed>(cancellationToken);

        lock (_gate)
        {
            if (_opened.Exists(feed => feed.OutlivedItsClose))
                return Task.FromException<ICameraFeed>(new CaptureFailedException(CameraCause.Unreapable));

            var opened = new PretendCameraFeed(clock, _picture.Value);
            _opened.Add(opened);
            FeedAt(_opened.Count).TrySetResult(opened);
            return Task.FromResult<ICameraFeed>(opened);
        }
    }

    /// <summary>The place of the feed at that open, made the first time either side asks for it.</summary>
    private TaskCompletionSource<PretendCameraFeed> FeedAt(int number)
    {
        while (_feeds.Count < number)
            _feeds.Add(new TaskCompletionSource<PretendCameraFeed>(TaskCreationOptions.RunContinuationsAsynchronously));
        return _feeds[number - 1];
    }
}

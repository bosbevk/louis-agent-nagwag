using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Service.Tests.Camera.Feed;

/// <summary>
/// The pretend camera's port with a program a test can keep from ending. It counts the openings and the reads, and
/// numbers each feed's pictures by a byte past their end, so a test can tell which one it was given.
/// </summary>
internal sealed class HeldEndFeedPort(TimeProvider clock) : ICameraFeedPort
{
    private readonly PretendCameraFeedPort _port = new(clock);
    private volatile TaskCompletionSource? _heldEnd;
    private int _openings;
    private int _readsBegun;

    /// <inheritdoc />
    public bool HoldsAChild => _port.HoldsAChild;

    /// <summary>How many feeds were opened.</summary>
    public int Openings => Volatile.Read(ref _openings);

    /// <summary>The pretend feed that opening gave, counting from one.</summary>
    public Task<PretendCameraFeed> OpenedAsync(int number) => _port.OpenedAsync(number);

    /// <summary>
    /// Whether this many pictures of the newest feed were read and handed over, which the read after them shows.
    /// </summary>
    public bool HasDealtWith(int pictures) => Volatile.Read(ref _readsBegun) > pictures;

    /// <summary>Keeps every program from ending from now on, until the test lets them go.</summary>
    public void HoldEnds() => _heldEnd = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Lets the held programs end.</summary>
    public void LetEndsGo() => _heldEnd?.TrySetResult();

    /// <inheritdoc />
    public Task EnsureVacantAsync(CancellationToken cancellationToken) => _port.EnsureVacantAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken)
    {
        var feed = await _port.OpenAsync(cancellationToken);
        Volatile.Write(ref _readsBegun, 0);
        Interlocked.Increment(ref _openings);
        return new HeldFeed(this, feed);
    }

    /// <summary>One open feed, its pictures numbered and its end held when the test says so.</summary>
    private sealed class HeldFeed(HeldEndFeedPort port, ICameraFeed feed) : ICameraFeed
    {
        private byte _picturesRead;

        /// <inheritdoc />
        public async Task<FeedPicture> ReadAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref port._readsBegun);
            var picture = await feed.ReadAsync(cancellationToken);
            return picture with { Jpeg = [.. picture.Jpeg, ++_picturesRead] };
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (port._heldEnd is { } held) await held.Task;
            await feed.DisposeAsync();
        }
    }
}

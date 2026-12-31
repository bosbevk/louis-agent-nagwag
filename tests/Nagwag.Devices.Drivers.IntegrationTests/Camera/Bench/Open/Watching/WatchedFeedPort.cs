using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Watching;

/// <summary>
/// The open camera's port with somebody counting beside it: every picture is tallied as it goes by, whether or not
/// anyone asked for it, and nothing else is changed.
/// </summary>
internal sealed class WatchedFeedPort(ICameraFeedPort port, TimeProvider clock) : ICameraFeedPort
{
    private volatile Opening? _newest;

    /// <summary>The newest opening, or none before the first.</summary>
    public Opening? Newest => _newest;

    /// <summary>What is done with each picture beside the counting, nothing unless a run asks for more.</summary>
    public Action<FeedPicture> Keep { get; set; } = _ => { };

    /// <inheritdoc />
    public bool HoldsAChild => port.HoldsAChild;

    /// <inheritdoc />
    public Task EnsureVacantAsync(CancellationToken cancellationToken) => port.EnsureVacantAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken)
    {
        // Before the program is started, so its start counts in how long the first picture takes.
        var opening = new Opening(new PictureTally(clock));
        _newest = opening;
        return new WatchedFeed(this, await port.OpenAsync(cancellationToken).ConfigureAwait(false), opening);
    }

    /// <summary>One opening: its pictures' tally, and the moment it is over.</summary>
    internal sealed class Opening(PictureTally tally)
    {
        private readonly TaskCompletionSource _over = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>What its pictures came to.</summary>
        public PictureTally Tally => tally;

        /// <summary>Done once its program was closed, whoever closed it.</summary>
        public Task Over => _over.Task;

        /// <summary>Says that it is over.</summary>
        public void End() => _over.TrySetResult();
    }

    /// <summary>One open feed, whose pictures are counted on their way.</summary>
    private sealed class WatchedFeed(WatchedFeedPort watcher, ICameraFeed feed, Opening opening) : ICameraFeed
    {
        /// <inheritdoc />
        public async Task<FeedPicture> ReadAsync(CancellationToken cancellationToken)
        {
            var picture = await feed.ReadAsync(cancellationToken).ConfigureAwait(false);
            opening.Tally.Take(picture);
            watcher.Keep(picture);
            return picture;
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await feed.DisposeAsync().ConfigureAwait(false);
            opening.End();
        }
    }
}

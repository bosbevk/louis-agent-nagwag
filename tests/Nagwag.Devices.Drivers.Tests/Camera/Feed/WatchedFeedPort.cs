using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed;

/// <summary>
/// The pretend camera's port with somebody counting beside it: the openings, the programs open at once, the reads at
/// once and the pictures read. A test can also keep an opening or a closing waiting, or make either of them break.
/// </summary>
internal sealed class WatchedFeedPort(TimeProvider clock) : ICameraFeedPort
{
    private readonly PretendCameraFeedPort _port = new(clock);
    private readonly Lock _gate = new();
    private readonly TaskCompletionSource _openingReached = NewStep();
    private volatile TaskCompletionSource _closingReached = NewStep();
    private volatile TaskCompletionSource? _heldOpening;
    private volatile TaskCompletionSource? _heldClosing;
    private volatile Exception? _closingFault;
    private volatile Exception? _lookFault;
    private CaptureFailedException? _failing;
    private int _openings;
    private int _programs;
    private int _mostPrograms;
    private int _reads;
    private int _mostReads;
    private int _picturesRead;

    /// <summary>What the pretend port says, unless a test made the look itself throw.</summary>
    public bool HoldsAChild => _lookFault is { } fault ? throw fault : _port.HoldsAChild;

    /// <summary>How many times an opening was begun, whatever came of it.</summary>
    public int Openings => Read(ref _openings);

    /// <summary>How many programs there are: every opening begun and not yet failed, called off or closed.</summary>
    public int Programs => Read(ref _programs);

    /// <summary>The most programs there ever were at once.</summary>
    public int MostPrograms => Read(ref _mostPrograms);

    /// <summary>The most reads that ever waited at once, on any of its feeds.</summary>
    public int MostReads => Read(ref _mostReads);

    /// <summary>How many pictures were read, on all of its feeds.</summary>
    public int PicturesRead => Read(ref _picturesRead);

    /// <summary>Done once an opening has begun.</summary>
    public Task OpeningReached => _openingReached.Task;

    /// <summary>Done once a closing has begun, since the last time closings were held.</summary>
    public Task ClosingReached => _closingReached.Task;

    /// <summary>The pretend feed that opening gave, counting from one and only the openings that worked.</summary>
    public Task<PretendCameraFeed> OpenedAsync(int number) => _port.OpenedAsync(number);

    /// <summary>Keeps every opening waiting from now on, until the test lets them go or it is called off.</summary>
    public void HoldOpenings() => _heldOpening = NewStep();

    /// <summary>Keeps every closing waiting from now on, as a program that takes a while to end does.</summary>
    public void HoldClosings()
    {
        _closingReached = NewStep();
        _heldClosing = NewStep();
    }

    /// <summary>Lets the held closings go.</summary>
    public void LetClosingsGo() => _heldClosing?.TrySetResult();

    /// <summary>Lets the program of a closed feed that refused to end go after all.</summary>
    public void LetStuckProgramGo(PretendCameraFeed feed)
    {
        feed.EndAtLast();
        EndProgram();
    }

    /// <summary>Makes every closing from now on throw this at its end, which no real port may do.</summary>
    public void BreakClosings(Exception fault) => _closingFault = fault;

    /// <summary>Makes every look at whether a program is held throw this, which no real port may do.</summary>
    public void BreakLooks(Exception fault) => _lookFault = fault;

    /// <summary>Makes the closings and the looks work again.</summary>
    public void MendEndings()
    {
        _closingFault = null;
        _lookFault = null;
    }

    /// <summary>Makes every opening from now on fail with this failure, or work again with none.</summary>
    public void FailOpenings(CaptureFailedException? failure)
    {
        lock (_gate)
            _failing = failure;
    }

    /// <summary>
    /// Whether this many pictures were read and dealt with, which the read that waits for the one after them shows.
    /// </summary>
    public bool HasDealtWith(int pictures)
    {
        lock (_gate)
            return _picturesRead == pictures && _reads > 0;
    }

    /// <inheritdoc />
    public async Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken)
    {
        var failing = BeginOpening();
        try
        {
            if (_heldOpening is { } held) await held.Task.WaitAsync(cancellationToken);
            if (failing is not null) throw failing;
            return new WatchedFeed(this, await _port.OpenAsync(cancellationToken));
        }
        catch
        {
            EndProgram();
            throw;
        }
    }

    /// <summary>Counts an opening begun, and gives the failure it is to meet.</summary>
    private CaptureFailedException? BeginOpening()
    {
        lock (_gate)
        {
            _openings++;
            _mostPrograms = Math.Max(_mostPrograms, ++_programs);
            _openingReached.TrySetResult();
            return _failing;
        }
    }

    /// <summary>Counts a program gone.</summary>
    private void EndProgram()
    {
        lock (_gate)
            _programs--;
    }

    /// <summary>Counts a read that waits now.</summary>
    private void BeginRead()
    {
        lock (_gate)
            _mostReads = Math.Max(_mostReads, ++_reads);
    }

    /// <summary>Counts a read over, and its picture when it brought one.</summary>
    private void EndRead(bool cameWithAPicture)
    {
        lock (_gate)
        {
            _reads--;
            if (cameWithAPicture) _picturesRead++;
        }
    }

    /// <summary>One of the counts, as it is now.</summary>
    private int Read(ref int count)
    {
        lock (_gate)
            return count;
    }

    /// <summary>Something a test waits for or lets go.</summary>
    private static TaskCompletionSource NewStep() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>One open feed, its reads and its closing counted.</summary>
    private sealed class WatchedFeed(WatchedFeedPort port, ICameraFeed feed) : ICameraFeed
    {
        private int _closed;

        /// <inheritdoc />
        public async Task<FeedPicture> ReadAsync(CancellationToken cancellationToken)
        {
            bool came = false;
            port.BeginRead();
            try
            {
                var picture = await feed.ReadAsync(cancellationToken);
                came = true;
                return picture;
            }
            finally
            {
                port.EndRead(came);
            }
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _closed, 1) == 1) return;

            port._closingReached.TrySetResult();
            if (port._heldClosing is { } held) await held.Task;
            await feed.DisposeAsync();

            // A program that refused to end is still there, so it goes on counting, and so does one whose closing
            // broke, since nobody saw it go.
            if (port._closingFault is { } fault) throw fault;
            if (!port._port.HoldsAChild) port.EndProgram();
        }
    }
}

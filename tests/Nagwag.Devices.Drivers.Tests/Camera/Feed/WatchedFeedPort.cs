using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Camera;

namespace Nagwag.Devices.Drivers.Tests.Camera.Feed;

/// <summary>
/// The pretend camera's port with somebody counting beside it: the openings, the programs open at once, the reads at
/// once and the pictures read. A test can also keep an opening, a read or a closing waiting, or make an opening or a
/// closing break.
/// </summary>
internal sealed class WatchedFeedPort(SteppedClock clock) : ICameraFeedPort
{
    /// <summary>How long real time is given for the clock to wake everybody who is due.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly PretendCameraFeedPort _port = new(clock);
    private readonly Lock _gate = new();
    private readonly Lock _making = new();
    private readonly TaskCompletionSource _openingReached = NewStep();
    private volatile TaskCompletionSource _closingReached = NewStep();
    private readonly TaskCompletionSource _lookReached = NewStep();
    private volatile TaskCompletionSource? _heldLook;
    private volatile TaskCompletionSource? _heldOpening;
    private volatile TaskCompletionSource? _heldRead;
    private volatile TaskCompletionSource? _heldClosing;
    private volatile Exception? _closingFault;
    private volatile Exception? _lookFault;
    private CaptureFailedException? _failing;
    private PretendCameraFeed? _newest;
    private int _readFromTheNewest;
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

    /// <summary>
    /// Whether an open camera is there whose every picture was read and dealt with, which the read that waits for the
    /// next one shows. Only then can the clock move on without running ahead of anybody.
    /// </summary>
    private bool WaitsForTheNextPicture
    {
        get
        {
            lock (_gate)
                return _reads > 0 && _newest?.PicturesSent == _readFromTheNewest;
        }
    }

    /// <summary>Done once an opening has begun.</summary>
    public Task OpeningReached => _openingReached.Task;

    /// <summary>Done once a closing has begun, since the last time closings were held or forgotten.</summary>
    public Task ClosingReached => _closingReached.Task;

    /// <summary>The pretend feed that opening gave, counting from one and only the openings that worked.</summary>
    public Task<PretendCameraFeed> OpenedAsync(int number) => _port.OpenedAsync(number);

    /// <summary>Done once a look for another program has begun, which comes before the first opening.</summary>
    public Task LookReached => _lookReached.Task;

    /// <summary>Keeps every look for another program waiting from now on, until the test lets them go.</summary>
    public void HoldTheLook() => _heldLook = NewStep();

    /// <summary>Ends the held looks: the camera is free, or this is in its way.</summary>
    public void EndTheLook(CaptureFailedException? inTheWay = null)
    {
        if (inTheWay is null) _heldLook?.TrySetResult();
        else _heldLook?.TrySetException(inTheWay);
    }

    /// <summary>Keeps every opening waiting from now on, until the test lets them go or it is called off.</summary>
    public void HoldOpenings() => _heldOpening = NewStep();

    /// <summary>Lets the held openings go.</summary>
    public void LetOpeningsGo() => _heldOpening?.TrySetResult();

    /// <summary>
    /// Keeps every read that begins from now on waiting, as a reader the machine gives no turn, until the test lets
    /// them go or it is called off.
    /// </summary>
    public void HoldReads() => _heldRead = NewStep();

    /// <summary>Lets the held reads go.</summary>
    public void LetReadsGo() => _heldRead?.TrySetResult();

    /// <summary>Keeps every closing waiting from now on, as a program that takes a while to end does.</summary>
    public void HoldClosings()
    {
        ForgetClosings();
        _heldClosing = NewStep();
    }

    /// <summary>Forgets the closings so far, so a test hears of the next one.</summary>
    public void ForgetClosings() => _closingReached = NewStep();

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

    /// <summary>Ends at once, unless a test keeps the look for another program waiting.</summary>
    public async Task EnsureVacantAsync(CancellationToken cancellationToken)
    {
        _lookReached.TrySetResult();
        if (_heldLook is { } held) await held.Task.WaitAsync(cancellationToken);
        await _port.EnsureVacantAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ICameraFeed> OpenAsync(CancellationToken cancellationToken)
    {
        var failing = BeginOpening();
        try
        {
            if (_heldOpening is { } held) await held.Task.WaitAsync(cancellationToken);
            if (failing is not null) throw failing;
            var feed = await MakeFeedAsync(cancellationToken);
            Watch((PretendCameraFeed)feed);
            return new WatchedFeed(this, feed);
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

    /// <summary>
    /// Moves the clock on by this much, or leaves it when no camera waits for its next picture then, and answers which.
    /// </summary>
    public bool TryMoveOn(TimeSpan time)
    {
        // A picture that is due may not be sent yet, and then a camera would seem to wait for the one after it. Waited
        // for outside the lock, since whoever is being woken may be making a feed.
        if (!WaitsForTheNextPicture || !clock.SeeEverybodyWoken(Patience)) return false;

        // Never while a feed is being made. It reads the clock and then starts its timer, and a clock that moved in
        // between would have it say of every picture that it was taken too early.
        lock (_making)
        {
            if (!WaitsForTheNextPicture) return false;

            clock.Advance(time);
            return true;
        }
    }

    /// <summary>Has the pretend port make a feed, or fail to, while the clock stands still for it.</summary>
    private Task<ICameraFeed> MakeFeedAsync(CancellationToken cancellationToken)
    {
        lock (_making)
            return _port.OpenAsync(cancellationToken);
    }

    /// <summary>Counts from nothing the pictures read of this feed, the newest from now on.</summary>
    private void Watch(PretendCameraFeed feed)
    {
        lock (_gate)
        {
            _newest = feed;
            _readFromTheNewest = 0;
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
            if (!cameWithAPicture) return;

            _picturesRead++;
            _readFromTheNewest++;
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
            // Looked at before the read is counted, so a read a test has seen begin is never held after all.
            var held = port._heldRead;
            port.BeginRead();
            try
            {
                if (held is not null) await held.Task.WaitAsync(cancellationToken);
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

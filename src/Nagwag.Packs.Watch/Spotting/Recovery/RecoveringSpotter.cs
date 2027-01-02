using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Spotting.Recovery;

/// <summary>
/// A spotter that leaves one that hangs behind and makes another, a few times and no more. Whatever keeps it from
/// looking is told to whoever made it and is in each look's answer, so nobody takes a blind watch for a quiet one.
/// </summary>
/// <remarks>
/// Decorator, with a Bulkhead's cap: a call that hangs in a native library can't be ended, so its thread and its memory
/// are lost until it comes back by itself. Without the cap a model that hangs each time would eat the computer.
/// </remarks>
/// <param name="first">
/// The spotter to start with, or none to make that one too. This one owns it, and each one it makes, and lets them go.
/// </param>
/// <param name="make">Makes another spotter. It runs beside the looks.</param>
/// <param name="longest">The longest one look may take.</param>
/// <param name="tell">Hears each piece of news, with its cause where there is one, for a log or a person.</param>
/// <param name="clock">The time.</param>
public sealed class RecoveringSpotter(
    ISpotter? first,
    Func<CancellationToken, Task<ISpotter>> make,
    TimeSpan longest,
    Action<RecoveryNews, Exception?> tell,
    TimeProvider clock) : ISpotter, IAsyncDisposable
{
    /// <summary>
    /// How many may hang while another is still made. Each keeps a thread and about half a gigabyte, so three hung
    /// ones are the most there can be.
    /// </summary>
    public const int MostHanging = 2;

    /// <summary>The longest that making one may take. It takes seconds, and far longer on a busy PC.</summary>
    public static readonly TimeSpan LongestMaking = TimeSpan.FromMinutes(1);

    /// <summary>How long after a failed making the next one starts.</summary>
    public static readonly TimeSpan PauseAfterFailure = TimeSpan.FromSeconds(10);

    private readonly Lock _gate = new();

    /// <summary>What was left behind and hasn't ended: hung spotters, and makings given up on.</summary>
    private readonly List<Task> _hanging = [];

    private SpotterInUse? _inUse = first is null ? null : new SpotterInUse(first, longest, clock);
    private SpotterMaking? _making;
    private long? _failedAt;
    private Exception? _lastFailure;
    private bool _hasGivenUp;
    private bool _isLetGo;

    /// <summary>
    /// Starts making a spotter where there is none, so it is there by the first photo. It waits for nothing, and what
    /// becomes of it is told as soon as it is known.
    /// </summary>
    public void Prepare()
    {
        if (BeginOne(isAtOnce: false) is { } making)
            _ = TakeOnceMadeAsync(making);
    }

    /// <summary>
    /// The same for somebody who waits for it: it says whether there is a spotter now. After one that failed the next
    /// is made without a pause.
    /// </summary>
    public async Task<bool> PrepareAsync(CancellationToken cancellationToken)
    {
        if (BeginOne(isAtOnce: true) is { } making)
            await TakeOnceMadeAsync(making).WaitAsync(cancellationToken);

        return HasOne();
    }

    /// <inheritdoc />
    public async Task<SpotterAnswer> LookAsync(PhotoToSpot photo, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (FindOne(photo, out var refused) is not { } inUse)
            return refused!;

        var answer = await inUse.LookAsync(photo, cancellationToken);
        if (answer is NotSpotted { Why: SpotterFailure.Stuck })
            LeaveBehind(inUse);

        return answer;
    }

    /// <inheritdoc />
    public void Forget()
    {
        // One made later starts with nothing to forget.
        lock (_gate)
            _inUse?.Forget();
    }

    /// <summary>
    /// Lets the spotter in use go, and one still being made once it is there. One that hangs is let go when it ends.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (TakeNoMore() is { } inUse)
            await inUse.LetGoAsync();
    }

    /// <summary>Whether there is a spotter to look with now.</summary>
    private bool HasOne()
    {
        lock (_gate)
            return _inUse is not null;
    }

    /// <summary>Starts making a spotter where there is none, and gives the making that runs, if any.</summary>
    private SpotterMaking? BeginOne(bool isAtOnce)
    {
        var news = new List<(RecoveryNews What, Exception? Why)>();
        SpotterMaking? making;
        lock (_gate)
        {
            if (isAtOnce)
                _failedAt = null;
            if (!_isLetGo && _inUse is null)
                MakeOneIfDue(news);
            making = _making;
        }

        Tell(news);
        return making;
    }

    /// <summary>The spotter that can look now, or none, with the answer that says why not.</summary>
    private SpotterInUse? FindOne(PhotoToSpot photo, out NotSpotted? refused)
    {
        var news = new List<(RecoveryNews What, Exception? Why)>();
        SpotterInUse? inUse;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isLetGo, this);
            TakeWhatWasMade(news);
            if (_inUse is null)
                MakeOneIfDue(news);

            inUse = _inUse;
            var why = _hasGivenUp ? SpotterFailure.GivenUp : SpotterFailure.Remaking;
            refused = inUse is null ? new NotSpotted(photo.Number, photo.TakenAt, why, _lastFailure) : null;
        }

        Tell(news);
        return inUse;
    }

    /// <summary>
    /// Puts a hung spotter aside and starts making another. Of two looks that hear of one hang, only the first does.
    /// </summary>
    private void LeaveBehind(SpotterInUse hung)
    {
        var news = new List<(RecoveryNews What, Exception? Why)>();
        lock (_gate)
        {
            if (_isLetGo || !ReferenceEquals(_inUse, hung))
                return;

            _inUse = null;
            _lastFailure = null;
            _failedAt = null;
            KeepAsHanging(hung.LetGoOnceFreeAsync);
            news.Add((RecoveryNews.Hung, null));
            MakeOneIfDue(news);
        }

        Tell(news);
    }

    /// <summary>Waits for this making's end or its longest time, and tells of it unless a look did so first.</summary>
    private async Task TakeOnceMadeAsync(SpotterMaking making)
    {
        await ((Task)making.Made).WaitAsync(LongestMaking, clock)
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        Tell(TakeIfStillAwaited(making));
    }

    /// <summary>Takes what came of this making, when no look has yet, and gives the news of it.</summary>
    private List<(RecoveryNews What, Exception? Why)> TakeIfStillAwaited(SpotterMaking making)
    {
        var news = new List<(RecoveryNews What, Exception? Why)>();
        lock (_gate)
        {
            if (!_isLetGo && ReferenceEquals(_making, making))
                TakeWhatWasMade(news);
        }

        return news;
    }

    /// <summary>Takes a new spotter into use, or notes why there is none. A making over its time is given up.</summary>
    private void TakeWhatWasMade(List<(RecoveryNews What, Exception? Why)> news)
    {
        if (_making is not { } making || (!making.Made.IsCompleted && !making.HasTaken(LongestMaking)))
            return;

        _making = null;
        if (making.Made.IsCompletedSuccessfully)
        {
            _inUse = new SpotterInUse(making.Made.Result, longest, clock);
            news.Add((RecoveryNews.Remade, null));
            return;
        }

        _lastFailure = making.Made.IsCompleted
            ? making.Made.Exception?.InnerException ?? new TaskCanceledException(making.Made)
            : new TimeoutException();
        _failedAt = clock.GetTimestamp();
        KeepAsHanging(making.GiveUpAsync);
        news.Add((RecoveryNews.NotMade, _lastFailure));
    }

    /// <summary>
    /// Starts making a spotter, unless one is being made, one failed a moment ago or too many hang. That last is told
    /// once each time it comes to it.
    /// </summary>
    private void MakeOneIfDue(List<(RecoveryNews What, Exception? Why)> news)
    {
        if (_making is not null)
            return;

        _hanging.RemoveAll(each => each.IsCompleted);
        var hadGivenUp = _hasGivenUp;
        _hasGivenUp = _hanging.Count > MostHanging;
        if (_hasGivenUp && !hadGivenUp)
            news.Add((RecoveryNews.GivenUp, _lastFailure));
        if (_hasGivenUp || (_failedAt is { } failed && clock.GetElapsedTime(failed) < PauseAfterFailure))
            return;

        _making = new SpotterMaking(make, clock);
    }

    /// <summary>Counts something as hanging until its end was waited for and it was let go.</summary>
    private void KeepAsHanging(Func<Task> letGo)
    {
        // On the pool, since letting a model go takes a while and the gate is held here.
        var ending = Task.Run(letGo);
        _hanging.Add(ending);

        // Nobody waits for it, so a letting go that fails must not go unheard.
        _ = ending.ContinueWith(
            static ended => _ = ended.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    /// <summary>Tells the news, outside the gate, in the order it came.</summary>
    private void Tell(List<(RecoveryNews What, Exception? Why)> news)
    {
        foreach (var (what, why) in news)
        {
            try
            {
                tell(what, why);
            }
            catch (Exception)
            {
                // A log that can't be written must not cost the look or the news after it, and there is nobody else
                // to tell. Each look's answer still says why nothing looks.
            }
        }
    }

    /// <summary>Lets nothing start from now on, and hands out the spotter in use, the first time only.</summary>
    private SpotterInUse? TakeNoMore()
    {
        lock (_gate)
        {
            _isLetGo = true;
            if (_making is { } making)
                KeepAsHanging(making.GiveUpAsync);

            var inUse = _inUse;
            _making = null;
            _inUse = null;
            return inUse;
        }
    }
}

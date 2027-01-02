namespace Nagwag.Packs.Watch.Movements.Waking.Taking.Packets;

/// <summary>
/// One burst's two ways to end, and what it came to. Its stills can end alone, so the packets already taken in are
/// still read, or all of it ends at once.
/// </summary>
internal sealed class PacketBurst : IDisposable
{
    private readonly CancellationToken _ending;
    private readonly CancellationTokenSource _time;
    private readonly CancellationTokenSource _cut;
    private readonly CancellationTokenSource _all;
    private readonly CancellationTokenSource _stills;
    private int _why = -1;

    /// <summary>One whose time begins now.</summary>
    /// <param name="longest">How long its stills may go on.</param>
    /// <param name="readsWithin">How long the packets taken in may still be read once the stills are over.</param>
    /// <param name="clock">The steady time.</param>
    /// <param name="quiet">The person asks for quiet, which ends all of it.</param>
    /// <param name="ending">The chat or its listening ends, and all of this with it.</param>
    /// <param name="stills">Where an ordinary look finds its stills, and stops it.</param>
    public PacketBurst(TimeSpan longest, TimeSpan readsWithin, TimeProvider clock, CancellationToken quiet,
        CancellationToken ending, BurstStills stills)
    {
        (Quiet, _ending, ReadsWithin, Stills) = (quiet, ending, readsWithin, stills);
        _time = new CancellationTokenSource(longest, clock);
        _cut = CancellationTokenSource.CreateLinkedTokenSource(quiet, ending);
        _all = CancellationTokenSource.CreateLinkedTokenSource(_cut.Token, stills.Stopped);
        _stills = CancellationTokenSource.CreateLinkedTokenSource(_all.Token, _time.Token);
        (Cut, Stop, StillsEnd) = (_cut.Token, _all.Token, _stills.Token);
    }

    /// <summary>
    /// How often quiet was asked for or lifted as its movement began, so nothing of it goes on after a quiet that is
    /// over again; none where only the token says so.
    /// </summary>
    public int? QuietChanges { get; init; }

    /// <summary>
    /// The person asks for quiet, or the chat or its listening ends. Only that keeps a photo the Eye has taken from
    /// being stored.
    /// </summary>
    public CancellationToken Cut { get; }

    /// <summary>The person asked for quiet, which <see cref="Stop"/> hears of a moment later.</summary>
    public CancellationToken Quiet { get; }

    /// <summary>Ends the stills and the reads.</summary>
    public CancellationToken Stop { get; }

    /// <summary>Ends the stills, and says nothing against reading what was taken in.</summary>
    public CancellationToken StillsEnd { get; }

    /// <summary>How long the packets taken in may still be read once the stills are over.</summary>
    public TimeSpan ReadsWithin { get; }

    /// <summary>Its stills, as an ordinary look finds them.</summary>
    public BurstStills Stills { get; }

    /// <summary>What it came to so far.</summary>
    public PacketTally Tally { get; init; } = new();

    /// <summary>Whether it got as far as taking stills.</summary>
    public bool HasBegun { get; private set; }

    /// <summary>Whether the log should have a line of it: it took stills, or the detector kept it from that.</summary>
    public bool IsWorthALine => HasBegun || Tally.DetectorFailures > 0;

    /// <summary>Why it ended. Quiet and the end of the chat stand above any reason of its own.</summary>
    public PacketEnd Why => (Volatile.Read(ref _why), HasBegun) switch
    {
        _ when Quiet.IsCancellationRequested => PacketEnd.Quiet,
        _ when _ending.IsCancellationRequested => PacketEnd.ListeningOver,
        _ when Stills.StoppedFor is { } stopped => stopped,
        ( >= 0 and var why, _) => (PacketEnd)why,
        (_, false) => PacketEnd.NoDetector,
        _ when _time.IsCancellationRequested => PacketEnd.TimeUp,
        _ => PacketEnd.Fault
    };

    /// <summary>It starts to take stills.</summary>
    public void Begin()
    {
        HasBegun = true;
        Stills.Begin();
    }

    /// <summary>Notes why it ends, unless something ended it before.</summary>
    public void NoteEnd(PacketEnd why) => Interlocked.CompareExchange(ref _why, (int)why, -1);

    /// <summary>Takes no more stills, for this reason.</summary>
    public Task EndStillsAsync(PacketEnd why)
    {
        NoteEnd(why);
        return _stills.CancelAsync();
    }

    /// <summary>Takes no more stills and reads nothing more, for this reason.</summary>
    public Task EndAllAsync(PacketEnd why)
    {
        NoteEnd(why);
        return _all.CancelAsync();
    }

    /// <summary>
    /// Ends all of it and takes nothing more in, for whoever finds that quiet came before the token says so.
    /// </summary>
    public Task CutOffAsync()
    {
        NoteEnd(PacketEnd.Quiet);
        return _cut.CancelAsync();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Stills.End();
        _stills.Dispose();
        _all.Dispose();
        _cut.Dispose();
        _time.Dispose();
    }
}

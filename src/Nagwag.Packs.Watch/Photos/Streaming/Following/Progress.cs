namespace Nagwag.Packs.Watch.Photos.Streaming.Following;

/// <summary>
/// How far one following of the Eye's queue is, over all the lines it takes. Only that one touches it.
/// </summary>
internal sealed class Progress
{
    private long? _readAt;

    /// <summary>No photo from before this moment is handed on.</summary>
    public required long Since { get; init; }

    /// <summary>
    /// Whether the watch's own asks held the camera open when this began. Another program may have had it open too.
    /// </summary>
    public required bool WasOpenBefore { get; init; }

    /// <summary>
    /// When the Eye was asked ahead of this run, or else first said yes in it; none until then. A closed camera took
    /// no photo before.
    /// </summary>
    public long? AllowedAt { get; set; }

    /// <summary>Whether numbers without a photo are of this run too, and not left from before.</summary>
    public bool IsPastTheOld { get; set; }

    /// <summary>Whether the older photos before its first were left out already, which is done once.</summary>
    public bool HasLeftOutTheOld { get; set; }

    /// <summary>Whether the Eye opened its camera for it, so photos may be in the queue.</summary>
    public bool WasOpen { get; set; }

    /// <summary>When the last photo or gap was handed on.</summary>
    public long HeardAt { get; set; }

    /// <summary>How many lines were lost since the last good read.</summary>
    public int Lost { get; set; }

    /// <summary>How long the Eye couldn't be reached before what is read now; nothing when it could.</summary>
    public TimeSpan Away { get; set; }

    /// <summary>Whether the Eye was started again, which nobody was told yet.</summary>
    public bool IsStartedAgain { get; set; }

    /// <summary>Whether all that is wanted was read.</summary>
    public bool IsEmpty { get; set; }

    /// <summary>When it ended, after which only the rest of the queue is read; none while it goes on.</summary>
    public long? EndedAt { get; private set; }

    /// <summary>Why the Eye gives no more photos; none when no more were wanted.</summary>
    public StreamTrouble? Why { get; private set; }

    /// <summary>Whether the queue was read in this run.</summary>
    public bool HasRead => _readAt is not null;

    /// <summary>No more photos are asked for, for this reason. The first one stands.</summary>
    public void End(StreamTrouble? why, TimeProvider clock)
    {
        if (EndedAt is null) (EndedAt, Why) = (clock.GetTimestamp(), why);
    }

    /// <summary>Whether it ended and the queue has nothing more of it.</summary>
    public bool IsOver(TimeSpan emptyAfter, TimeProvider clock) =>
        EndedAt is { } ended && (IsEmpty || !WasOpen || clock.GetElapsedTime(Math.Max(ended, HeardAt)) >= emptyAfter);

    /// <summary>
    /// The queue could be read, so the Eye is there. Whether it is for the first time since it was started again.
    /// </summary>
    public bool NoteGoodRead(long began, TimeProvider clock)
    {
        var isStartedAgain = IsStartedAgain;
        // A line that was given up because of the start says nothing about the network.
        if (Lost > 0 && !isStartedAgain && _readAt is { } before) Away = clock.GetElapsedTime(before, began);
        (_readAt, Lost, IsStartedAgain) = (began, 0, false);
        return isStartedAgain;
    }
}

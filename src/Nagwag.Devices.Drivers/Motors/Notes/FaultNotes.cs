using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// Notes each fault of the head once: in a hold at once, and in a start or a turn right after that one's own note. One
/// that such a note has told is not noted again until the next turn begins.
/// </summary>
internal sealed class FaultNotes(HeadNotes notes)
{
    private readonly Lock _gate = new();

    // Every fault of this hold that was told, or waits to be.
    private readonly HashSet<HeadFault> _known = [];
    private readonly List<(HeadFault Fault, DateTimeOffset FoundUtc)> _untold = [];
    private bool _isStartOver;
    private bool _isTurning;

    /// <summary>
    /// Looks at all that is wrong now, as the pass that began at this time found it, and notes what is new. While a
    /// start or a turn is under way it only remembers, since that one's own note may still tell it.
    /// </summary>
    public void Look(IReadOnlyCollection<HeadFault> found, DateTimeOffset foundUtc) =>
        NoteAll(TakeNews(found, foundUtc));

    /// <summary>
    /// Forgets every fault, now that a new turn is asked for. From here on that turn's own note may tell what goes
    /// wrong.
    /// </summary>
    public void BeginTurn()
    {
        lock (_gate)
        {
            _known.Clear();
            _isTurning = true;
        }
    }

    /// <summary>
    /// Keeps that the turn has ended, and which fault its note tells, or none, and notes what that note left out. Hand
    /// the turn's own note over first, so it stands before these.
    /// </summary>
    public void EndTurn(HeadFault? told)
    {
        (HeadFault Fault, DateTimeOffset FoundUtc)[] leftOut;
        lock (_gate)
        {
            _isTurning = false;
            KeepTold(told);
            leftOut = TakeUntold();
        }

        NoteAll(leftOut);
    }

    /// <summary>
    /// Keeps that the start has ended, and which fault its note tells, or none, and notes what that note left out. Hand
    /// the start's own note over first, so it stands before these.
    /// </summary>
    public void EndStart(HeadFault? told)
    {
        (HeadFault Fault, DateTimeOffset FoundUtc)[] leftOut;
        lock (_gate)
        {
            _isStartOver = true;
            KeepTold(told);
            leftOut = TakeUntold();
        }

        NoteAll(leftOut);
    }

    /// <summary>Keeps that this fault was told, under the gate.</summary>
    private void KeepTold(HeadFault? told)
    {
        if (told is null) return;

        _known.Add(told);
        _untold.RemoveAll(news => news.Fault == told);
    }

    /// <summary>Takes the faults to note now, each with the time it was found.</summary>
    private (HeadFault Fault, DateTimeOffset FoundUtc)[] TakeNews(
        IReadOnlyCollection<HeadFault> found, DateTimeOffset foundUtc)
    {
        lock (_gate)
        {
            _untold.AddRange(found.Where(_known.Add).Select(fault => (fault, foundUtc)));

            // One that mended before the start or the turn was over is no news of the hold. A stall is over as soon as
            // its motor is let go, so that one is always told.
            foreach (var (fault, _) in _untold.Where(news => !IsStillNews(news.Fault)).ToArray())
            {
                _known.Remove(fault);
                _untold.RemoveAll(news => news.Fault == fault);
            }

            return TakeUntold();
        }

        bool IsStillNews(HeadFault fault) => fault.Reason is PartReason.OverCurrent || found.Contains(fault);
    }

    /// <summary>
    /// Takes what is to be noted now, under the gate: nothing while a start's or a turn's own note may still tell it.
    /// </summary>
    private (HeadFault Fault, DateTimeOffset FoundUtc)[] TakeUntold()
    {
        if (!_isStartOver || _isTurning) return [];

        var untold = _untold.ToArray();
        _untold.Clear();
        return untold;
    }

    /// <summary>Hands over a note of each of these, with the time it was found.</summary>
    private void NoteAll((HeadFault Fault, DateTimeOffset FoundUtc)[] news)
    {
        foreach (var (fault, at) in news) notes.Hand(HeadNote.Of(fault, at));
    }
}

using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// Notes each fault of the head once, in the hold it is found in. One that a start or a turn has told already is not
/// noted again until the next turn begins.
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
    public void Look(IReadOnlyCollection<HeadFault> found, DateTimeOffset foundUtc)
    {
        foreach (var (fault, at) in TakeNews(found, foundUtc)) notes.Hand(HeadNote.Of(fault, at));
    }

    /// <summary>Forgets every fault, now that the loop takes a new turn.</summary>
    public void BeginTurn()
    {
        lock (_gate)
        {
            _known.Clear();
            _isTurning = true;
        }
    }

    /// <summary>Keeps that the turn has ended, and which fault its note tells, or none.</summary>
    public void EndTurn(HeadFault? told)
    {
        lock (_gate)
        {
            _isTurning = false;
            KeepTold(told);
        }
    }

    /// <summary>
    /// Keeps that the start has ended, and which fault its note tells, or none. Hand that note over first, so it stands
    /// before those of the hold.
    /// </summary>
    public void EndStart(HeadFault? told)
    {
        lock (_gate)
        {
            _isStartOver = true;
            KeepTold(told);
        }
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

            if (!_isStartOver || _isTurning) return [];

            var news = _untold.ToArray();
            _untold.Clear();
            return news;
        }

        bool IsStillNews(HeadFault fault) => fault.Reason is PartReason.OverCurrent || found.Contains(fault);
    }
}

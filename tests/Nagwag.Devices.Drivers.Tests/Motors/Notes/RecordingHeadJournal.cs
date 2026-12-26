using LouisAgent.Choices;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Tests.Motors.Notes;

/// <summary>
/// A journal that keeps every note the head's driver sent it, in order. A note comes a moment after what it tells of,
/// so a test waits for it. A test can also make the journal throw after each note, or hang on the next one.
/// </summary>
internal sealed class RecordingHeadJournal : IHeadJournal
{
    private readonly Lock _gate = new();
    private readonly List<HeadNote> _notes = [];
    private volatile bool _throws;
    private ManualResetEventSlim? _held;

    /// <summary>Every note kept so far.</summary>
    public IReadOnlyList<HeadNote> Notes
    {
        get
        {
            lock (_gate)
                return [.. _notes];
        }
    }

    /// <summary>The notes of turns alone that were kept so far.</summary>
    public IReadOnlyList<HeadNote> Turns => [.. Notes.Where(IsOfATurn)];

    /// <summary>Waits until this many starts have left their note, and gives those of all that have.</summary>
    public IReadOnlyList<HeadNote> WaitForStarts(int count) =>
        WaitFor(note => note.Finding.Wire().StartsWith("start_", StringComparison.Ordinal), count);

    /// <summary>Waits until this many turns have left their note, and gives those of all that have.</summary>
    public IReadOnlyList<HeadNote> WaitForTurns(int count) => WaitFor(IsOfATurn, count);

    /// <summary>Waits for this many notes of faults found while the head held, and gives all there are.</summary>
    public IReadOnlyList<HeadNote> WaitForHolds(int count) =>
        WaitFor(note => note.Finding is HeadFinding.FaultWhileHolding, count);

    /// <summary>Waits until there are this many notes of whatever kind, and gives all there are.</summary>
    public IReadOnlyList<HeadNote> WaitForNotes(int count) => WaitFor(_ => true, count);

    /// <summary>Makes every write from now on throw, after it keeps its note.</summary>
    public void Break() => _throws = true;

    /// <summary>
    /// Hangs on the next note, once that is kept, until this is set. Wait first for each note that is still to come, or
    /// it hangs on one of those.
    /// </summary>
    public ManualResetEventSlim HoldTheNext() => _held = new ManualResetEventSlim();

    /// <summary>Keeps the note, then hangs or throws, if a test asked for that.</summary>
    public void Write(HeadNote note)
    {
        var held = Interlocked.Exchange(ref _held, null);
        lock (_gate)
            _notes.Add(note);

        // Longer than any test waits, so one that waits for this note's caller runs out of patience first.
        held?.Wait(HeadRig.Patience * 2);
        if (_throws) throw new InvalidOperationException();
    }

    /// <summary>Whether this is the note of a turn.</summary>
    private static bool IsOfATurn(HeadNote note) => note.Asked is not null;

    /// <summary>Waits until this many such notes are kept, and gives all there are by then.</summary>
    private IReadOnlyList<HeadNote> WaitFor(Func<HeadNote, bool> isMeant, int count)
    {
        IReadOnlyList<HeadNote> found = [];
        Assert.That(() => (found = [.. Notes.Where(isMeant)]).Count,
            Is.GreaterThanOrEqualTo(count).After(HeadRig.Patience.Seconds).Seconds.PollEvery(1).MilliSeconds,
            "how many notes there are");
        return found;
    }
}

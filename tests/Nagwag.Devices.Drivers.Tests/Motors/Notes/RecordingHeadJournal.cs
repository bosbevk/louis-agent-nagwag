using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Tests.Motors.Notes;

/// <summary>
/// A journal that keeps every note the head's driver sent it, in order. A test can make it throw after each, or hold
/// the next one's caller, as a program's journal that goes wrong.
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

    /// <summary>The notes of turns alone, without the one its start wrote.</summary>
    public IReadOnlyList<HeadNote> Turns => [.. Notes.Where(note => note.Asked is not null)];

    /// <summary>Makes every write from now on throw, after it keeps its note.</summary>
    public void Break() => _throws = true;

    /// <summary>Holds the caller of the next write, once its note is kept, until this is set.</summary>
    public ManualResetEventSlim HoldTheNext() => _held = new ManualResetEventSlim();

    /// <summary>Keeps the note, then holds its caller or throws, if a test asked for that.</summary>
    public void Write(HeadNote note)
    {
        var held = Interlocked.Exchange(ref _held, null);
        lock (_gate)
            _notes.Add(note);

        held?.Wait(HeadRig.Patience);
        if (_throws) throw new InvalidOperationException();
    }
}

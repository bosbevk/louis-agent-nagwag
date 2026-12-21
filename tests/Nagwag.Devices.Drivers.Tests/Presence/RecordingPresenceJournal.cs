using Nagwag.Devices.Drivers.Presence.Notes;

namespace Nagwag.Devices.Drivers.Tests.Presence;

/// <summary>
/// A journal that keeps every note the presence sensor's driver sent it, in order, and can be made to throw after
/// keeping each, as a program's journal that goes wrong.
/// </summary>
internal sealed class RecordingPresenceJournal : IPresenceJournal
{
    private readonly Lock _gate = new();
    private readonly List<PresenceNote> _notes = [];
    private volatile bool _throws;

    /// <summary>Every note kept so far.</summary>
    public IReadOnlyList<PresenceNote> Notes
    {
        get
        {
            lock (_gate)
                return [.. _notes];
        }
    }

    /// <summary>The cause of every note kept so far.</summary>
    public IReadOnlyList<PresenceCause> Causes => [.. Notes.Select(note => note.Cause)];

    /// <summary>Makes every write from now on throw, after it keeps its note.</summary>
    public void Break() => _throws = true;

    /// <summary>Keeps the note, then throws if the journal was broken.</summary>
    public void Write(PresenceNote note)
    {
        lock (_gate)
            _notes.Add(note);

        if (_throws) throw new InvalidOperationException();
    }
}

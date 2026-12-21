using Nagwag.Devices.Drivers.Presence.Notes;

namespace Nagwag.Devices.Drivers.Tests.Presence;

/// <summary>
/// A journal that keeps every note the presence sensor's driver sent it, in order, and can be made to throw after
/// keeping each, as a program's journal that goes wrong, or to hold the writer's thread, as one stuck on its disk.
/// </summary>
internal sealed class RecordingPresenceJournal : IPresenceJournal
{
    private readonly Lock _gate = new();
    private readonly List<PresenceNote> _notes = [];
    private volatile bool _throws;
    private TaskCompletionSource? _hold;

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

    /// <summary>Holds every write from now on, after it keeps its note, until the test lets go.</summary>
    public void HoldWrites()
    {
        lock (_gate)
            _hold ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Lets every held write go on, and later writes through.</summary>
    public void LetGo()
    {
        TaskCompletionSource? hold;
        lock (_gate)
        {
            hold = _hold;
            _hold = null;
        }

        hold?.TrySetResult();
    }

    /// <summary>Keeps the note, then waits while the writes are held, then throws if the journal was broken.</summary>
    public void Write(PresenceNote note)
    {
        TaskCompletionSource? hold;
        lock (_gate)
        {
            _notes.Add(note);
            hold = _hold;
        }

        hold?.Task.GetAwaiter().GetResult();
        if (_throws) throw new InvalidOperationException();
    }
}

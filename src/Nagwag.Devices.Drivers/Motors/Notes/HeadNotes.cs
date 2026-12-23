using System.Diagnostics.CodeAnalysis;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// Takes every note the head's driver makes and writes them to the journal beside it, one at a time and in order.
/// Whoever hands one over never waits, however slow the journal is.
/// </summary>
/// <remarks>
/// Producer and consumer, over a queue that has an end. The loop hands notes over while its edges keep the motors'
/// switch closed, so it must never wait for a journal that may hang. A full queue loses the newest note, since the
/// older ones tell how the trouble began.
/// </remarks>
internal sealed class HeadNotes(IHeadJournal journal)
{
    /// <summary>The most notes that may wait, far more than one trouble gives.</summary>
    private const int MostWaiting = 16;

    private readonly Lock _gate = new();
    private readonly Queue<HeadNote> _waiting = new();
    private bool _isWriting;

    /// <summary>Takes one note to be written soon, unless too many wait already.</summary>
    public void Hand(HeadNote note)
    {
        lock (_gate)
        {
            if (_waiting.Count == MostWaiting) return;

            _waiting.Enqueue(note);
            if (_isWriting) return;
            _isWriting = true;
        }

        // A thread of its own for as long as notes wait, since the journal may hang. It never keeps the program from
        // ending, so nobody has to stop it, and a note made during the head's stop is written too.
        _ = Task.Factory.StartNew(WriteAll, CancellationToken.None, TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
    }

    /// <summary>Writes every note that waits, until none does.</summary>
    private void WriteAll()
    {
        while (TryTakeNext(out var note))
        {
            try
            {
                journal.Write(note);
            }
            catch (Exception)
            {
                // The journal is the program's, and a note that couldn't be written changes nothing it tells of.
            }
        }
    }

    /// <summary>Takes the note that has waited longest, and says no when none waits, which ends the writing.</summary>
    private bool TryTakeNext([NotNullWhen(true)] out HeadNote? note)
    {
        lock (_gate)
        {
            // Both under one lock, or a note handed over in between would wait for a writer that has just left.
            _isWriting = _waiting.TryDequeue(out note);
            return _isWriting;
        }
    }
}

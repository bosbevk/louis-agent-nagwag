using System.Diagnostics.CodeAnalysis;

namespace Nagwag.Devices.Drivers.Notes;

/// <summary>
/// Takes every note a driver makes and writes them to its journal beside it, one at a time and in order. Whoever hands
/// one over never waits, however slow the journal is.
/// </summary>
/// <remarks>
/// Producer and consumer, over a queue that has an end. A loop that protects a part hands its notes over between two
/// looks at that part, so it must never wait for a journal that may hang. A full queue loses the newest note, since the
/// older ones tell how the trouble began.
/// </remarks>
internal sealed class NoteQueue<TNote>(Action<TNote> write)
    where TNote : class
{
    /// <summary>The most notes that may wait, far more than one trouble gives.</summary>
    private const int MostWaiting = 16;

    private readonly Lock _gate = new();
    private readonly Queue<TNote> _waiting = new();

    // Ends as the writer leaves, or none while nobody writes.
    private TaskCompletionSource? _writing;

    /// <summary>What starts the writer, on a thread of its own unless told otherwise.</summary>
    public TaskScheduler Scheduler { get; init; } = TaskScheduler.Default;

    /// <summary>Ends once every note handed over so far is written, or right away when nobody writes.</summary>
    public Task AllWritten
    {
        get
        {
            lock (_gate)
                return _writing?.Task ?? Task.CompletedTask;
        }
    }

    /// <summary>Takes one note to be written soon, unless too many wait already, and never throws.</summary>
    public void Hand(TNote note)
    {
        lock (_gate)
        {
            // A full queue goes on to the writer too, since it may be full because that one couldn't start.
            if (_waiting.Count < MostWaiting) _waiting.Enqueue(note);
            if (_writing is not null) return;
            _writing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        // A thread of its own for as long as notes wait, since the journal may hang. It never keeps the program from
        // ending, so nobody has to stop it, and a note made during a driver's stop is written too.
        try
        {
            _ = Task.Factory.StartNew(WriteAll, CancellationToken.None, TaskCreationOptions.LongRunning, Scheduler);
        }
        catch (Exception)
        {
            // No memory left for a thread, say. That is nothing the part did wrong, so its driver never hears of it.
            TakeTheWriterBack();
        }
    }

    /// <summary>
    /// Lets go whoever waits for a writer that never came. The notes stay, and the next one tries to start it again.
    /// </summary>
    private void TakeTheWriterBack()
    {
        lock (_gate)
        {
            _writing?.SetResult();
            _writing = null;
        }
    }

    /// <summary>Writes every note that waits, until none does.</summary>
    private void WriteAll()
    {
        while (TryTakeNext(out var note))
        {
            try
            {
                write(note);
            }
            catch (Exception)
            {
                // The journal is the program's, and a note that couldn't be written changes nothing it tells of.
            }
        }
    }

    /// <summary>Takes the note that has waited longest, and says no when none waits, which ends the writing.</summary>
    private bool TryTakeNext([NotNullWhen(true)] out TNote? note)
    {
        lock (_gate)
        {
            if (_waiting.TryDequeue(out note)) return true;

            // Both under one lock, or a note handed over in between would wait for a writer that has just left.
            _writing?.SetResult();
            _writing = null;
            return false;
        }
    }
}

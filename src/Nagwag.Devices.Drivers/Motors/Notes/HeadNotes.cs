using Nagwag.Devices.Drivers.Notes;

namespace Nagwag.Devices.Drivers.Motors.Notes;

/// <summary>
/// Takes every note the head's driver makes and has the journal write them beside it. Whoever hands one over never
/// waits, which the loop can't, since its edges keep the motors' switch closed.
/// </summary>
internal sealed class HeadNotes(IHeadJournal journal)
{
    private readonly NoteQueue<HeadNote> _queue = new(journal.Write);

    /// <summary>Takes one note to be written soon, unless too many wait already.</summary>
    public void Hand(HeadNote note) => _queue.Hand(note);
}

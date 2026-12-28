using Nagwag.Devices.Drivers.Notes;

namespace Nagwag.Devices.Drivers.Presence.Notes;

/// <summary>
/// Takes every note the presence sensor's loops make and has the program's journal write them beside those loops. No
/// loop ever waits for that journal, so one that hangs never keeps somebody from being noticed.
/// </summary>
/// <remarks>
/// Decorator: it is a journal itself, so a loop writes to it as to any other and can't tell that it only hands over.
/// </remarks>
internal sealed class PresenceNotes(IPresenceJournal journal) : IPresenceJournal
{
    private readonly NoteQueue<PresenceNote> _queue = new(journal.Write);

    /// <summary>Ends once the journal has been given every note made so far.</summary>
    public Task AllWritten => _queue.AllWritten;

    /// <inheritdoc />
    public void Write(PresenceNote note) => _queue.Hand(note);
}

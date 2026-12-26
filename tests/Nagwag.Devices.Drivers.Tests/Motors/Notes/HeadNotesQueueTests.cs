using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors.Notes;

namespace Nagwag.Devices.Drivers.Tests.Motors.Notes;

/// <summary>The head's notes wait in a queue that has an end, and whoever hands one over never waits at all.</summary>
public sealed class HeadNotesQueueTests
{
    /// <summary>
    /// With the journal held in the first note, twenty more are handed over at once. Those that found the queue full
    /// are lost, and never one that was already waiting.
    /// </summary>
    [Test]
    public async Task AFullQueue_DropsTheNewNote_AndNeverWaits()
    {
        var journal = new RecordingHeadJournal();
        using var held = journal.HoldTheNext();
        var notes = new HeadNotes(journal);

        // Beside the test, so a hand-over that waits is seen to.
        var first = Task.Run(() => notes.Hand(NoteOf(0)));
        journal.WaitForNotes(1);
        var others = Task.Run(() =>
        {
            for (int number = 1; number <= 20; number++) notes.Hand(NoteOf(number));
        });
        Assert.That(await HeadRig.ReasonOfAsync(Task.WhenAll(first, others)), Is.Null, "the notes handed over");

        held.Set();
        journal.WaitForNotes(17);

        // One more, so a note that shouldn't come would stand before it.
        notes.Hand(NoteOf(99));
        Assert.That(journal.WaitForNotes(18).Select(note => note.Asked!.PanDegrees),
            Is.EqualTo(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 99 }));
    }

    /// <summary>A turn's note that this number tells from every other.</summary>
    private static HeadNote NoteOf(int number)
    {
        var unread = new HeadNote.Motor(null, null, 0);
        return new HeadNote(HeadFinding.TurnLanded, DateTimeOffset.UnixEpoch, unread, unread)
        {
            Asked = new AimAngles(number, 0)
        };
    }
}

using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Told;

/// <summary>What the chat's AI hears of the photos the program opened by itself.</summary>
public sealed class WatchNotesTests
{
    /// <summary>The note whose photo opened is named once, with the next line, and not again.</summary>
    [Test]
    public void APhotoThatOpened_IsHandedOverOnce()
    {
        var notes = new WatchNotes(TimeProvider.System);
        var photo = Guid.NewGuid();
        notes.Add(new NewsOrigin(NoticingSensors.Radar, photo), DateTimeOffset.UtcNow, "I see man 1.");
        notes.Add(new NewsOrigin(NoticingSensors.Radar), DateTimeOffset.UtcNow, "I couldn't take a photo.");
        notes.TakeNew();

        notes.NoteOpened(photo);
        var (first, second) = (notes.TakeNew(), notes.TakeNew());

        Assert.Multiple(() =>
        {
            Assert.That(first.Opened?.Number, Is.EqualTo(1));
            Assert.That(second.Opened, Is.Null);
        });
    }
}

using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Tests.Movements.Keeping;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Told;

/// <summary>What the chat's AI hears, beside what was told, of what the program did by itself.</summary>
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

    /// <summary>A photo nobody was told of opened last, so the AI doesn't hear that the one before it did.</summary>
    [Test]
    public void APhotoNeverToldOf_TakesThePlaceOfTheOneBefore()
    {
        var notes = new WatchNotes(TimeProvider.System);
        var photo = Guid.NewGuid();
        notes.Add(new NewsOrigin(NoticingSensors.Radar, photo), DateTimeOffset.UtcNow, "I see man 1.");

        notes.NoteOpened(photo);
        notes.NoteOpened(Guid.NewGuid());

        Assert.That(notes.TakeNew().Opened, Is.Null);
    }

    /// <summary>Words that came too late are kept with the event, and the chat's AI never gets them as told.</summary>
    [Test]
    public void WordsKeptAside_AreNoNote()
    {
        var kept = new NotedPhotos();
        var (at, photo) = (DateTimeOffset.UtcNow, new EyePhoto(new byte[] { 1 }, ""));
        var notes = new WatchNotes(TimeProvider.System) { Keeper = kept };

        notes.KeepAside(at, photo, "The man is at the van.");

        Assert.Multiple(() =>
        {
            var aside = new ToldLine(at, "The man is at the van.", null, photo) { IsAside = true };
            Assert.That(kept.Told, Is.EqualTo(new[] { aside }));
            Assert.That(notes.TakeNew().Notes, Is.Empty);
        });
    }

    /// <summary>Each line the person reads is kept beside the event too, all that was seen with it.</summary>
    [Test]
    public void ALineTheyRead_IsKeptWithTheEvent()
    {
        var kept = new NotedPhotos();
        var at = DateTimeOffset.UtcNow;
        var notes = new WatchNotes(TimeProvider.System) { Keeper = kept };

        notes.Add(new NewsOrigin(NoticingSensors.Radar), at, "I see man 1.", "I see man 1 with a lamp.");

        var line = new ToldLine(at, "I see man 1.", "I see man 1 with a lamp.", null);
        Assert.That(kept.Told, Is.EqualTo(new[] { line }));
    }

    /// <summary>
    /// The newest look's time and the time now go with every line after it, also when the story was handed over
    /// already, so "is he still there?" goes by them.
    /// </summary>
    [Test]
    public void TheNewestLooksTime_GoesWithEveryLine()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 24, 19, 0, 0, TimeSpan.Zero));
        var look = new ToldStory(clock.GetUtcNow(), "man 1: here since 19:00:00");
        var notes = new WatchNotes(clock) { Story = () => look };
        notes.TakeNew();

        clock.Advance(TimeSpan.FromMinutes(4));
        var later = notes.TakeNew();

        Assert.That((later.Story, later.LookedAt, later.Now), Is.EqualTo(("", "19:00", "19:04")));
    }

    /// <summary>A look answers who is there now for fifteen seconds, and no longer.</summary>
    [TestCase(0, true)]
    [TestCase(15, true)]
    [TestCase(16, false)]
    public void WhoTheLookShowed_IsOfNowForFifteenSeconds(int seconds, bool isOfNow)
    {
        const string shown = "The one in the blue shirt was there at 19:00:00.";
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 24, 19, 0, 0, TimeSpan.Zero));
        var look = new ToldStory(clock.GetUtcNow(), "") { Shown = shown };
        var notes = new WatchNotes(clock) { Story = () => look };

        clock.Advance(TimeSpan.FromSeconds(seconds));

        Assert.That(notes.TakeNew().SeenNow, Is.EqualTo(isOfNow ? shown : ""));
    }

    /// <summary>Beside the sensors a look tells who is there for five minutes, and an older one makes no yes.</summary>
    [TestCase(40, true)]
    [TestCase(300, true)]
    [TestCase(301, false)]
    public void WhoTheLookShowed_GoesWithTheSensorsForFiveMinutes(int seconds, bool isLately)
    {
        const string shown = "The woman in the blue dress was there at 13:12:50.";
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 24, 19, 0, 0, TimeSpan.Zero));
        var look = new ToldStory(clock.GetUtcNow(), "") { Shown = shown };
        var notes = new WatchNotes(clock) { Story = () => look };

        clock.Advance(TimeSpan.FromSeconds(seconds));

        Assert.That(notes.TellShownLately(), Is.EqualTo(isLately ? shown : ""));
    }

    /// <summary>Who was last seen is the newest look's to say, and with no look there is nobody.</summary>
    [Test]
    public void WhoWasLastSeen_IsOfTheNewestLook()
    {
        const string seen = "I last saw the woman in the blue dress at 19:00.";
        var notes = new WatchNotes(TimeProvider.System);
        var before = notes.TellLastSeen();

        notes.Story = () => new ToldStory(DateTimeOffset.UnixEpoch, "") { LastSeen = seen };

        Assert.That((before, notes.TellLastSeen()), Is.EqualTo(("", seen)));
    }
}

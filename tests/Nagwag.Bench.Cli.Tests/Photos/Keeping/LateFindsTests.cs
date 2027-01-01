using System.Text.Json;
using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.Failures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping;

/// <summary>What the person finder makes of a photo is written with it, however late and whatever came since.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class LateFindsTests : IDisposable
{
    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);
    private static readonly FoundInPhoto Nothing = new([]);

    private static readonly FoundInPhoto Somebody =
        new([PhotoFind.Of(new SpottedBox(SpottedKind.Person, new ViewArea(0.1, 0.3, 0.2, 0.6), 0.87))]);

    private readonly string _person = Directory.CreateTempSubdirectory("late-finds-").FullName;
    private readonly List<string> _said = [];

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_person, recursive: true);

    /// <summary>
    /// On photos that nobody read, somebody, nobody and not looked at yet are three different things in the file.
    /// </summary>
    [Test]
    public async Task APhotoNobodyRead_SaysWhatWasFound_OrThatNothingWas()
    {
        await using (var kept = Open())
        {
            EyePhoto[] photos = [Photo(1), Photo(2), Photo(3)];
            foreach (var photo in photos) _ = kept.KeepAsync(Event(Began), photo);
            kept.NoteFound(photos[0], Somebody);
            kept.NoteFound(photos[1], Nothing);
        }

        using var index = JsonDocument.Parse(await File.ReadAllTextAsync(
            Path.Combine(FolderOf("20-15-03"), "agents", KeptEvent.FileName)));
        var found = index.RootElement.GetProperty("photos").EnumerateArray()
            .Select(photo => photo.GetProperty("found")).ToList();
        Assert.That(found[0][0].GetRawText(), Does.Contain("\"person\"").And.Contain("0.87"));
        Assert.That(found[1].GetRawText(), Is.EqualTo("[]"), "looked, nothing found");
        Assert.That(found[2].ValueKind, Is.EqualTo(JsonValueKind.Null), "not looked at yet");
    }

    /// <summary>
    /// Far more finds at once than the disk's queue holds are all written, and push no photo out. Nobody is told that
    /// anything went wrong.
    /// </summary>
    [Test]
    public async Task ManyFindsAtOnce_AreAllWritten()
    {
        const int all = 300;
        await using (var kept = Open())
        {
            List<EyePhoto> photos = [.. Enumerable.Range(1, all).Select(number => Photo(number))];
            foreach (var photo in photos) Assert.That(await kept.KeepAsync(Event(Began), photo), Is.Null);
            foreach (var photo in photos) kept.NoteFound(photo, Nothing);
            Assert.That(await kept.KeepAsync(Event(Began), Photo(all + 1)), Is.Null);
        }

        var found = Read("20-15-03").Photos.Count(photo => photo.Found is not null);
        Assert.That((found, _said.Count), Is.EqualTo((all, 0)));
    }

    /// <summary>
    /// A photo that was looked at once another event had begun has its find in its own event, also when only its file
    /// was still held and the picture wasn't.
    /// </summary>
    [Test]
    public async Task AFindOfTheEventBefore_StandsInThatEvent()
    {
        await using (var kept = Open())
        {
            EyePhoto[] photos = [Photo(1), Photo(2)];
            await kept.KeepAsync(Event(Began), photos[0]);
            await kept.KeepAsync(Event(Began.AddHours(1)), photos[1]);
            var copy = photos[0] with { Jpeg = default };
            Assert.That(kept.FindFile(copy), Does.EndWith("photo-1.jpg"));

            kept.NoteFound(copy, Somebody);
            kept.NoteFound(photos[1], Nothing);
        }

        Assert.That(Read("20-15-03").Photos.Single().Found, Has.Count.EqualTo(1));
        Assert.That(Read("21-15-03").Photos.Single().Found, Is.Empty);
    }

    /// <summary>
    /// Each of the six photos of a set says what the Looking agent made of it. A reading that failed or couldn't tell
    /// was no look at all.
    /// </summary>
    [TestCase(0, null, ModelSaid.Nobody)]
    [TestCase(1, null, ModelSaid.Person)]
    [TestCase(null, null, null)]
    [TestCase(null, ReadingFailure.TimedOut, null)]
    public async Task ASetThatWasRead_IsSaidOnEachOfItsPhotos(int? people, ReadingFailure? failure, ModelSaid? said)
    {
        List<EyePhoto> photos = [.. Enumerable.Range(1, 7).Select(number => Photo(number))];
        await using (var kept = Open())
        {
            foreach (var photo in photos) await kept.KeepAsync(Event(Began), photo);
            kept.NoteRead(Set(photos[..6], people, failure));
        }

        var written = Read("20-15-03").Photos;
        Assert.That(written.Take(6).Select(photo => photo.Looker), Is.All.EqualTo(said));
        Assert.That(written[6].Looker, Is.Null, "the photo after them was in no set");
    }

    /// <summary>
    /// A photo in two sets keeps the one that saw somebody, whichever came first, and a set read once another event had
    /// begun is still said on its own photos.
    /// </summary>
    [Test]
    public async Task APhotoInTwoSets_KeepsTheMostThatWasSeen([Values] bool isPersonFirst)
    {
        EyePhoto[] photos = [Photo(1), Photo(2), Photo(3)];
        await using (var kept = Open())
        {
            await kept.KeepAsync(Event(Began), photos[0]);
            await kept.KeepAsync(Event(Began), photos[1]);
            await kept.KeepAsync(Event(Began.AddHours(1)), photos[2]);
            kept.NoteRead(Set([photos[0], photos[1]], isPersonFirst ? 1 : 0));
            kept.NoteRead(Set([photos[1]], isPersonFirst ? 0 : 1));
        }

        Assert.That(Read("20-15-03").Photos[1].Looker, Is.EqualTo(ModelSaid.Person));
        Assert.That(Read("21-15-03").Photos.Single().Looker, Is.Null);
    }

    /// <summary>
    /// A model that answers once another event has begun has its whole answer in the event of its photo: the reading,
    /// its strip, the line that was told and the scene, beside the scene that was there.
    /// </summary>
    [Test]
    public async Task AnAnswerOfTheEventBefore_IsWhollyInThatEvent()
    {
        EyePhoto[] photos = [Photo(1), Photo(2)];
        await using (var kept = Open())
        {
            await kept.KeepAsync(Event(Began), photos[0]);
            kept.KeepScene(Scene(1, "first"));
            await kept.KeepAsync(Event(Began.AddHours(1)), photos[1]);
            kept.NoteRead(new WatchPhotoRead(photos[0], WatchPhotoStage.Action, null, "walks to the gate", 1)
            {
                Action = new WatchActionRead(new byte[] { 7 }, [], null)
            });
            kept.NoteTold(new ToldLine(Began.AddHours(1), "A man walks to the gate.", null, photos[0]));
            kept.KeepScene(Scene(1, "later"));
        }

        var (before, now, folder) = (Read("20-15-03"), Read("21-15-03"), FolderOf("20-15-03"));
        var reading = before.Photos.Single().Readings.Single();
        Assert.That((reading.Said, reading.StripFile), Is.EqualTo(("walks to the gate", "strip-1.jpg")));
        Assert.That(File.Exists(Path.Combine(folder, "strips", "strip-1.jpg")), Is.True);
        Assert.That(before.Told!.Select(line => (line.Said, line.Photo)),
            Is.EqualTo(new[] { ("A man walks to the gate.", (int?)1) }));
        Assert.That(File.ReadAllText(Path.Combine(folder, "story.txt")), Does.Contain("A man walks to the gate."));
        Assert.That(File.ReadAllText(Path.Combine(folder, "scene.svg")), Is.EqualTo("person later"));
        Assert.That(File.ReadAllText(Path.Combine(folder, "agents", "scene.json")),
            Does.Contain("\"first\"").And.Contain("\"later\""));
        Assert.That((now.Photos.Single().Readings.Count, now.Told!.Count), Is.EqualTo((0, 0)));
    }

    /// <summary>What comes late of an event that was cleared away goes nowhere, and nobody hears of a fault.</summary>
    [Test]
    public async Task WhatComesLateOfAnEventThatIsGone_MakesNothing()
    {
        await using (var kept = Open())
        {
            var photo = Photo(1);
            await kept.KeepAsync(Event(Began), photo);
            await kept.KeepAsync(Event(Began.AddHours(1)), Photo(2));
            Directory.Delete(FolderOf("20-15-03"), recursive: true);
            kept.NoteFound(photo, Somebody);
            kept.NoteFound(Photo(3), Somebody);
            kept.NoteRead(Set([photo], 1));
            kept.NoteTold(new ToldLine(Began.AddHours(1), "A man is at the gate.", null, photo));
            kept.KeepScene(Scene(1, "later"));
        }

        Assert.That((Directory.Exists(FolderOf("20-15-03")), _said.Count), Is.EqualTo((false, 0)));
    }

    /// <summary>An event written before any of this was kept still opens, and calls no photo empty.</summary>
    [Test]
    public async Task AnOlderEvent_StillOpens()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_person, "older")).FullName;
        await File.WriteAllTextAsync(Path.Combine(folder, KeptEvent.FileName), """
            {"startedAt":"2026-12-30T18:15:03Z","noticedBy":"radar","lookingModel":"a","managerModel":"b",
            "photos":[{"file":"photo-1.jpg","takenAt":"2026-12-30T18:15:04Z","askedFor":false,"readings":[]}]}
            """);

        Assert.That(KeptEvent.Read(folder)?.Photos.Single(), Has.Property(nameof(KeptPhoto.Found)).Null);
    }

    private KeptPhotos Open() => new(new KeptPhotosOptions(), _person, ("looker", "manager"), new TwoHoursAhead(Began))
    {
        Say = _said.Add
    };

    private string FolderOf(string time) =>
        Path.Combine(_person, "Documents", "louis-agent Eye", "events", "2026-12-31", time);

    private KeptEvent Read(string time) => KeptEvent.Read(Path.Combine(FolderOf(time), "agents"))!;

    /// <summary>A reading of these photos together that counted so many people; none when it couldn't tell.</summary>
    private static WatchPhotoRead Set(IReadOnlyList<EyePhoto> photos, int? people, ReadingFailure? failure = null)
    {
        var prior = photos.SkipLast(1).Select((photo, at) => new WatchActionFrame(photo, at + 1)).ToList();
        var answer = new DoingReading([], "", DoingSeen.Clear) { Count = people };
        return new WatchPhotoRead(photos[^1], WatchPhotoStage.Action, null, null)
        {
            Action = new WatchActionRead(null, prior, failure) { Answer = failure is null ? answer : null }
        };
    }

    /// <summary>
    /// An open camera gives a photo that is asked for and one of its own as the same picture. It is kept once, with
    /// what was found and read of either.
    /// </summary>
    [Test]
    public async Task OnePictureThatCameTwice_IsKeptOnce_WithWhatIsKnownOfBoth([Values] bool isAskedFor)
    {
        await using (var kept = Open())
        {
            var (first, again) = (Photo(1), Photo(1) with { CaptureSequence = 3 });
            await kept.KeepAsync(Event(Began), first);
            await kept.KeepAsync(Event(Began), Photo(2));
            Assert.That(await kept.KeepAsync(Event(Began) with { IsAskedFor = isAskedFor }, again), Is.Null);
            kept.NoteFound(first, Somebody);
            kept.NoteRead(new WatchPhotoRead(again, WatchPhotoStage.Story, null, "a man", 1));
            kept.NoteTold(new ToldLine(Began.AddSeconds(4), "I see a man.", "I see a man.", again));
        }

        var index = Read("20-15-03");
        Assert.That(index.Photos.Select(photo => photo.TakenAt),
            Is.EqualTo(new[] { Began.AddSeconds(1), Began.AddSeconds(2) }));
        Assert.That((index.Photos[0].Found!.Count, index.Photos[0].Readings.Count, index.Photos[0].AskedFor),
            Is.EqualTo((1, 1, isAskedFor)));
        Assert.That(index.Told!.Single().Photo, Is.EqualTo(1));
        Assert.That(Directory.GetFiles(Path.Combine(FolderOf("20-15-03"), "photos")), Has.Length.EqualTo(2));
    }

    private static PhotoScene Scene(long number, string words) => new(number, Began.AddSeconds(number),
        IsMaybe: false, "{}", words, $"model {words}", $"person {words}");

    private static PhotoEvent Event(DateTimeOffset at) => new(at, NoticingSensors.Radar);

    private static EyePhoto Photo(long number) => new(new byte[] { 1 }, "")
    {
        CaptureSequence = number,
        TakenAt = Began.AddSeconds(number)
    };
}

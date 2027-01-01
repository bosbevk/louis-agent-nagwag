using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Beside;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Late;
using Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Beside;

/// <summary>The film strip the Looking agent got is kept with the event, and never at the cost of a photo.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class KeptStripsTests : IDisposable
{
    private static readonly PhotoEvent During =
        new(WrittenEvents.Photo(0).TakenAt!.Value, NoticingSensors.MotionSensor);

    private readonly WrittenEvents _written = new();

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    private string Strips => Path.Combine(_written.Folder, "strips");

    /// <summary>
    /// A strip is the very one that was sent, under the number of its newest photo, and its reading names it. A look at
    /// six photos one by one had none.
    /// </summary>
    [Test]
    public async Task AStripThatWasSent_IsKeptAsItWas()
    {
        EyePhoto[] photos = [.. Enumerable.Range(1, 3).Select(number => WrittenEvents.Photo(number))];
        await using (var kept = _written.Open())
        {
            foreach (var photo in photos) _ = kept.KeepAsync(During, photo);
            kept.NoteRead(Read(photos[1], new byte[] { 7, 8, 9 }));
            kept.NoteRead(Read(photos[2], strip: null));
        }

        Assert.That(Directory.GetFiles(Strips).Select(Path.GetFileName), Is.EqualTo(new[] { "strip-2.jpg" }));
        Assert.That(File.ReadAllBytes(Path.Combine(Strips, "strip-2.jpg")), Is.EqualTo(new byte[] { 7, 8, 9 }));
        Assert.That(KeptEvent.Read(_written.Agents)!.Photos.SelectMany(photo => photo.Readings)
            .Select(reading => reading.StripFile), Is.EqualTo(new[] { "strip-2.jpg", null }));
        Assert.That(Directory.GetFiles(_written.Agents, "*.saving"), Is.Empty);
    }

    /// <summary>
    /// The reading says which photos are on its strip. With one that isn't kept among them nobody can tell, and then it
    /// says none.
    /// </summary>
    [Test]
    public async Task AReading_SaysWhichPhotosAreOnItsStrip()
    {
        EyePhoto[] photos = [.. Enumerable.Range(1, 4).Select(number => WrittenEvents.Photo(number))];
        await using (var kept = _written.Open())
        {
            foreach (var photo in photos[..3]) _ = kept.KeepAsync(During, photo);
            kept.NoteRead(Read(photos[1], new byte[] { 7 }, photos[0]));
            kept.NoteRead(Read(photos[2], new byte[] { 7 }, photos[3]));
        }

        var written = KeptEvent.Read(_written.Agents)!.Photos;
        Assert.That(written[1].Readings.Single().StripPhotos, Is.EqualTo(new[] { 1, 2 }));
        Assert.That(written[2].Readings.Single().StripPhotos, Is.Null);
    }

    /// <summary>A strip of a photo that isn't kept, since quiet came over, is kept nowhere.</summary>
    [Test]
    public async Task AStripOfAPhotoThatIsntKept_IsNotKept()
    {
        await using (var kept = _written.Open())
        {
            _ = kept.KeepAsync(During, WrittenEvents.Photo(1));
            kept.NoteRead(Read(WrittenEvents.Photo(2), new byte[] { 7 }));
        }

        Assert.That(Directory.GetFiles(Strips), Is.Empty);
    }

    /// <summary>
    /// Strips whose folder takes no file cost no photo and no reading, and the person isn't told that photos are lost.
    /// </summary>
    [Test]
    public async Task AStripThatCantBeWritten_CostsNoPhoto()
    {
        List<string> said = [];
        List<LossCause?> lost = [];
        await using (var kept = _written.Open())
        {
            kept.Say = said.Add;
            lost.Add(await kept.KeepAsync(During, WrittenEvents.Photo(1)));
            Directory.Delete(Strips);
            await File.WriteAllTextAsync(Strips, "no folder any more");
            for (var number = 2; number <= 30; number++)
            {
                var photo = WrittenEvents.Photo(number);
                lost.Add(await kept.KeepAsync(During, photo));
                kept.NoteRead(Read(photo, new byte[] { 7 }));
            }
        }

        Assert.That((lost.Count(one => one is not null), said.Count), Is.EqualTo((0, 0)));
        Assert.That(KeptEvent.Read(_written.Agents)!.Photos.Count(photo => photo.Readings.Count == 1),
            Is.EqualTo(29));
    }

    /// <summary>On a disk that is nearly full the last room is for the photos, and a strip isn't written.</summary>
    [TestCase(-1, 0)]
    [TestCase(0, 1)]
    public async Task OnANearlyFullDisk_TheRoomIsForThePhotos(int more, int kept)
    {
        await _written.WriteAsync();
        List<Exception> failures = [];
        var shelf = new EventShelf(_written.Root, TimeSpan.FromDays(7), long.MaxValue, TimeProvider.System);
        await using (var copies = new EventCopies(shelf, failures.Add) { FindFree = _ => EventCopies.LeastFree + more })
            copies.KeepStrip(new PhotoFile(_written.Folder, 1), new byte[] { 7 });

        Assert.That((Directory.GetFiles(Strips).Length, failures.Count), Is.EqualTo((kept, 1 - kept)));
    }

    /// <summary>An event cleared away before or while its strip is written doesn't come back for that.</summary>
    [Test]
    public async Task AnEventThatIsGone_StaysGone([Values] bool isGoneBefore)
    {
        await _written.WriteAsync();
        if (isGoneBefore) Directory.Delete(_written.Folder, recursive: true);
        var shelf = new EventShelf(_written.Root, TimeSpan.FromDays(7), long.MaxValue, TimeProvider.System);
        await using (var copies = new EventCopies(shelf, _ => { }) { FindFree = ClearAway })
            copies.KeepStrip(new PhotoFile(_written.Folder, 1), new byte[] { 7 });

        Assert.That(Directory.Exists(_written.Folder), Is.False);

        long ClearAway(string folder)
        {
            Directory.Delete(folder, recursive: true);
            return long.MaxValue;
        }
    }

    /// <summary>What lies beside the photos counts in the room that all events have.</summary>
    [Test]
    public async Task AStrip_CountsInTheRoom()
    {
        await _written.WriteAsync();
        var shelf = new EventShelf(_written.Root, TimeSpan.FromDays(9999), 1_000_000, TimeProvider.System);
        Assert.That(shelf.TryMakeRoom(1, _written.Folder), Is.True);

        await using (var copies = new EventCopies(shelf, _ => { }))
            copies.KeepStrip(new PhotoFile(_written.Folder, 1), new byte[900_000]);

        Assert.That(shelf.TryMakeRoom(200_000, _written.Folder), Is.False);
    }

    private static WatchPhotoRead Read(EyePhoto photo, byte[]? strip, params EyePhoto[] prior)
    {
        // Written out, since a plain null here would become an empty strip and not none.
        var sent = strip is null ? (ReadOnlyMemory<byte>?)null : strip.AsMemory();
        return new WatchPhotoRead(photo, WatchPhotoStage.Action, null, "walks", 1)
        {
            Action = new WatchActionRead(sent, [.. prior.Select((one, at) => new WatchActionFrame(one, at + 1))], null)
        };
    }
}

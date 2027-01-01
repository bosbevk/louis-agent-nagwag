using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Staying;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Bench.Testing.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Sorting;

/// <summary>
/// With only people, cars and animals kept, an event that is over says of each photo why it stays, and the empty ones
/// are put away.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class JudgedEventsTests : IDisposable
{
    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);

    private static readonly FoundInPhoto Nothing = new([], [], [])
    {
        HasFaintPerson = false,
        PlacesLooked = 6
    };

    private static readonly FoundInPhoto Somebody = Nothing with
    {
        Boxes = [PhotoFind.Of(new SpottedBox(SpottedKind.Person, new ViewArea(0.1, 0.3, 0.2, 0.6), 0.31))]
    };

    private readonly string _root = Directory.CreateTempSubdirectory("judged-events-").FullName;
    private readonly FakeTimeProvider _clock = new(Began);
    private readonly KeptLines _log = new();

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>
    /// At the program's end every event is over: each photo says why it stays, and the one nothing keeps lies among the
    /// empty photos, where its line says since when.
    /// </summary>
    [Test]
    public async Task EachPhoto_SaysWhyItStays_AndTheEmptyOneIsPutAway()
    {
        EyePhoto[] photos = [Photo(1), Photo(2), Photo(3)];
        await using (var kept = Open(isOn: true))
        {
            await KeepAsync(kept, photos);
            kept.NoteFound(photos[0], Somebody);
            kept.NoteFound(photos[1], Nothing);
            kept.NoteRead(SawNobody(photos[..2]));
        }

        Assert.That(Read(), Is.EqualTo(new KeepReason?[]
            { KeepReason.MaybePerson, KeepReason.Nothing, KeepReason.NotChecked }));
        Assert.That(ListPhotos(), Is.EqualTo(new[]
        {
            "2026-12-31/18-15-03/photos/photo-1.jpg", "2026-12-31/18-15-03/photos/photo-3.jpg",
            "2026-12-31/18-15-03/with-boxes/photo-1.jpg", "empty-photos/2026-12-31/18-15-03/photo-2.jpg"
        }));
        Assert.That(ReadPhotos().Select(photo => photo.PutAwayAt), Is.EqualTo(new DateTimeOffset?[]
            { null, Began, null }));
        Assert.That(_log.Lines, Is.EqualTo(new[]
        {
            "The event of 2026-12-31T18:15:03.000Z is over. 1 of its 3 photos are empty, and go after a day."
        }));
    }

    /// <summary>As it ships the setting is off, and then nothing is judged, written or counted.</summary>
    [Test]
    public async Task WithTheSettingOff_NothingIsJudged()
    {
        var photo = Photo(1);
        await using (var kept = Open(isOn: false))
        {
            await KeepAsync(kept, [photo]);
            kept.NoteFound(photo, Nothing);
            kept.NoteRead(SawNobody([photo]));
        }

        Assert.That((Read().Single(), _log.Lines.Count), Is.EqualTo(((KeepReason?)null, 0)));
        Assert.That(ListPhotos(), Is.EqualTo(new[] { "2026-12-31/18-15-03/photos/photo-1.jpg" }));
    }

    /// <summary>
    /// An event is judged once nothing came to it for a minute, not while it goes on. Somebody found in it after that
    /// has it judged again.
    /// </summary>
    [Test]
    public async Task AnEvent_IsJudgedOnceItIsOver_AndAgainAfterALateFind()
    {
        var photo = Photo(1);
        await using var kept = Open(isOn: true);
        await KeepAsync(kept, [photo]);
        kept.NoteRead(SawNobody([photo]));
        await SettleAsync(kept, number: 2);
        Assert.That(Read()[0], Is.Null, "it goes on");

        await PassAsync(() => Read()[0] is KeepReason.NotChecked);
        kept.NoteFound(photo, Somebody);

        await PassAsync(() => Read()[0] is KeepReason.MaybePerson);
    }

    private KeptPhotos Open(bool isOn)
    {
        var options = new KeptPhotosOptions
        {
            Folder = _root,
            OnlyPeopleCarsAnimals = isOn
        };
        return new KeptPhotos(options, _root, ("looker", "manager"), _clock) { FindLog = () => _log };
    }

    private static async Task KeepAsync(KeptPhotos kept, IEnumerable<EyePhoto> photos)
    {
        foreach (var photo in photos) await kept.KeepAsync(new PhotoEvent(Began, NoticingSensors.Radar), photo);
    }

    /// <summary>Waits until all that was noted before is written: the worker does one thing at a time.</summary>
    private static Task SettleAsync(KeptPhotos kept, long number) => KeepAsync(kept, [Photo(number)]);

    /// <summary>Lets the minutes go by until this is so.</summary>
    private async Task PassAsync(Func<bool> isSo)
    {
        for (var tries = 0; tries < 200 && !isSo(); tries++)
        {
            _clock.Advance(TimeSpan.FromMinutes(1));
            await Task.Delay(10);
        }

        Assert.That(isSo(), Is.True);
    }

    private KeepReason?[] Read() => [.. ReadPhotos().Select(photo => photo.Stays)];

    private IReadOnlyList<KeptPhoto> ReadPhotos()
    {
        var folder = Path.Combine(_root, "2026-12-31", "18-15-03");
        return KeptEvent.Read(EventPaths.Find(folder)!.Agents)!.Photos;
    }

    private string[] ListPhotos() =>
    [
        .. Directory.GetFiles(_root, "photo-*.jpg", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(_root, file).Replace('\\', '/')).Order(StringComparer.Ordinal)
    ];

    /// <summary>A reading of these photos together that saw nobody.</summary>
    private static WatchPhotoRead SawNobody(IReadOnlyList<EyePhoto> photos)
    {
        var prior = photos.SkipLast(1).Select((photo, at) => new WatchActionFrame(photo, at + 1)).ToList();
        return new WatchPhotoRead(photos[^1], WatchPhotoStage.Action, null, null)
        {
            Action = new WatchActionRead(null, prior, null)
            {
                Answer = new DoingReading([], "", DoingSeen.Clear) { Count = 0 }
            }
        };
    }

    private static EyePhoto Photo(long number) => new(EvalPictures.Read(EvalPicture.Dog), "")
    {
        CaptureSequence = number,
        TakenAt = Began.AddSeconds(number)
    };

    /// <summary>A log that keeps its lines.</summary>
    private sealed class KeptLines : ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Enqueue(formatter(state, exception));
    }
}

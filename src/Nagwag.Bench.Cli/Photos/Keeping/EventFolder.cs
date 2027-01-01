using System.Globalization;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Scenes;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Storage.Closing;

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>The one event whose photos are being written now, in a folder closed to other people.</summary>
internal sealed class EventFolder
{
    /// <summary>
    /// The most photos in one folder. The index is written again with each, so an endless visit goes on in a new one.
    /// </summary>
    public const int MostPhotos = 500;

    private readonly TimeProvider _clock;

    /// <summary>Where each photo stands in the index, by its number in the camera's order.</summary>
    private readonly Dictionary<long, int> _places = [];

    private readonly SceneFiles _scenes;

    private KeptEvent _index;

    private EventFolder(string path, KeptEvent index, TimeProvider clock) =>
        (Path, _index, _clock, _scenes) = (path, index, clock, new SceneFiles(path));

    /// <summary>The folder's full path.</summary>
    public string Path { get; }

    /// <summary>Whether the next photo needs a new folder: this one is full, or somebody took it away.</summary>
    public bool IsOver => _index.Photos.Count >= MostPhotos || !Directory.Exists(Path);

    /// <summary>Makes a new one under this folder, with its index in it and no photo yet.</summary>
    /// <param name="root">The folder of all events.</param>
    /// <param name="about">What is known of the event as it begins.</param>
    /// <param name="clock">The time now and the person's zone.</param>
    /// <param name="makePrivate">What makes the folder closed to others, which a test may have refuse.</param>
    public static EventFolder Create(string root, KeptEvent about, TimeProvider clock,
        Action<string>? makePrivate = null)
    {
        // A folder the person had already keeps the rights they gave it. Only our own are closed.
        if (!Directory.Exists(root)) PrivateFolder.Make(root);
        if (PrivateFolder.IsLink(root)) throw new IOException();

        var name = EventName.Of(about.StartedAt, clock);
        while (Directory.Exists(System.IO.Path.Combine(root, name.Path)))
            name = name with { Number = name.Number + 1 };

        var path = System.IO.Path.Combine(root, name.Path);
        var day = System.IO.Path.GetDirectoryName(path)!;
        var isNewDay = !Directory.Exists(day);
        try
        {
            (makePrivate ?? PrivateFolder.Make)(path);
            about.Write(path, isFirst: true);
        }
        catch (Exception)
        {
            // Or a disk that is full or keeps no rights would get one more empty folder with each photo.
            TryDelete(System.IO.Path.Combine(path, KeptEvent.SavingName));
            EmptyFolder.TryRemove(path);
            if (isNewDay) EmptyFolder.TryRemove(day);
            throw;
        }

        return new EventFolder(path, about, clock);
    }

    /// <summary>Keeps this photo as it was taken and gives its file. When it can't be, nothing of it is left.</summary>
    /// <param name="photo">The photo.</param>
    /// <param name="during">The event as it is known by now, and whether the person asked for this photo.</param>
    public string Add(EyePhoto photo, PhotoEvent during)
    {
        var number = _index.Photos.Count + 1;
        var kept = new KeptPhoto(NameOf(number), photo.TakenAt ?? _clock.GetUtcNow(), during.IsAskedFor, [])
        {
            Strip = KeptStrip.Of(photo.Strip)
        };
        var before = _index;
        // Named before it is there, so the cleaning knows each photo of ours even after a crash in between.
        Write(before with { NoticedBy = before.NoticedBy | during.By, Photos = [.. before.Photos, kept] });
        try
        {
            Save(number, photo.Jpeg.Span);
        }
        catch (Exception)
        {
            Write(before);
            throw;
        }

        _places[photo.CaptureSequence] = number - 1;
        return System.IO.Path.Combine(Path, NameOf(number));
    }

    /// <summary>Makes this photo's file, which has its own name only once it is whole.</summary>
    private void Save(int number, ReadOnlySpan<byte> jpeg)
    {
        var saving = System.IO.Path.Combine(Path, SavingNameOf(number));
        try
        {
            using (var file = new FileStream(saving, FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 0))
                file.Write(jpeg);
            // It takes no other file's place: one that was there already isn't ours.
            File.Move(saving, System.IO.Path.Combine(Path, NameOf(number)), overwrite: false);
        }
        catch (Exception)
        {
            TryDelete(saving);
            throw;
        }
    }

    /// <summary>Takes this file away where the disk lets us, so what went wrong first is what is told.</summary>
    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // It stays, and goes with its event.
        }
    }

    /// <summary>Writes what was read beside its photo. A reading of a photo that isn't here is left out.</summary>
    /// <param name="capture">The photo's number in the camera's order.</param>
    /// <param name="reading">What was read; none when it was only searched for people.</param>
    /// <param name="found">What was found in it before; none when this reading says nothing of that.</param>
    public void Note(long capture, KeptReading? reading, FoundInPhoto? found)
    {
        if (!_places.TryGetValue(capture, out var place)) return;

        var photos = _index.Photos.ToArray();
        photos[place] = photos[place].With(found) with
        {
            Readings = reading is null ? photos[place].Readings : [.. photos[place].Readings, reading]
        };
        Write(_index with { Photos = photos });
    }

    /// <summary>Writes what was found on a photo only as the person opened it, by its number here.</summary>
    public void NoteFoundLater(int number, FoundInPhoto found)
    {
        if (_index.WithFound(number, found) is { } next) Write(next);
    }

    /// <summary>
    /// Writes a line the person read. One about a photo that isn't here is of another event, and is left out.
    /// </summary>
    /// <param name="line">The line, with no photo's number yet.</param>
    /// <param name="capture">The photo it speaks of, by the camera's order; none when it speaks of none.</param>
    public void NoteTold(KeptLine line, long? capture)
    {
        int? photo = capture is { } taken && _places.TryGetValue(taken, out var place) ? place + 1 : null;
        if (capture is not null && photo is null) return;

        Write(_index with { Told = [.. _index.Told ?? [], line with { Photo = photo }] });
    }

    /// <summary>Writes which photos of the event were lost, beside those that are here.</summary>
    public void NoteLost(IReadOnlyList<PhotoLoss> losses) =>
        Write(_index with { Lost = [.. _index.Lost, .. losses] });

    /// <summary>Writes the scene of a look beside its photo. One of a photo that isn't here is left out.</summary>
    public void KeepScene(PhotoScene scene)
    {
        if (_places.TryGetValue(scene.CaptureSequence, out var place)) _scenes.Add(scene, NameOf(place + 1));
    }

    /// <summary>What a photo's file is called.</summary>
    public static string NameOf(int number) => string.Create(CultureInfo.InvariantCulture, $"photo-{number}.jpg");

    /// <summary>What that file is called while it is being written.</summary>
    public static string SavingNameOf(int number) => $"{NameOf(number)}.saving";

    private void Write(KeptEvent next)
    {
        next.Write(Path, isFirst: false);
        _index = next;
    }
}

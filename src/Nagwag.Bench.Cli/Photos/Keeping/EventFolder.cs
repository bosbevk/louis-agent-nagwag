using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Late;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Photos.Keeping.Scenes;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Storage.Closing;

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>The one event whose photos are being written now, in a folder closed to other people.</summary>
internal sealed class EventFolder
{
    private readonly TimeProvider _clock;
    private readonly EventPaths _paths;

    /// <summary>Where each photo stands in the index, by its number in the camera's order.</summary>
    private readonly Dictionary<long, int> _places = [];

    private readonly SceneFiles _scenes;

    private KeptEvent _index;

    /// <summary>Whether the story on the disk says all that is known by now.</summary>
    private bool _isStoryWhole;

    private EventFolder(EventPaths paths, KeptEvent index, TimeProvider clock) =>
        (_paths, _index, _clock, _scenes) = (paths, index, clock, new SceneFiles(paths));

    /// <summary>The folder's full path.</summary>
    public string Path => _paths.Folder;

    /// <summary>Whether the next photo needs a new folder, since somebody took this one away.</summary>
    public bool IsOver => !_paths.CanTakePhotos;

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

        var paths = EventPaths.OfNew(System.IO.Path.Combine(root, name.Path));
        var day = System.IO.Path.GetDirectoryName(paths.Folder)!;
        var isNewDay = !Directory.Exists(day);
        try
        {
            // What is made in a closed folder is closed too.
            (makePrivate ?? PrivateFolder.Make)(paths.Folder);
            foreach (var folder in paths.Folders) Directory.CreateDirectory(folder);
            about.Write(paths.Agents, isFirst: true);
        }
        catch (Exception)
        {
            // Or a disk that is full or keeps no rights would get one more empty folder with each photo.
            TryDelete(paths.SavingOf(paths.Index));
            foreach (var folder in paths.Folders) EmptyFolder.TryRemove(folder);
            EmptyFolder.TryRemove(paths.Folder);
            if (isNewDay) EmptyFolder.TryRemove(day);
            throw;
        }

        return new EventFolder(paths, about, clock);
    }

    /// <summary>
    /// Keeps this photo as it was taken and gives its number here. When it can't be, nothing of it is left, and one
    /// that came before is kept once.
    /// </summary>
    /// <param name="photo">The photo.</param>
    /// <param name="during">The event as it is known by now, and whether the person asked for this photo.</param>
    public int Add(EyePhoto photo, PhotoEvent during)
    {
        if (TryJoin(photo, during) is { } same) return same;

        var number = _index.Photos.Count + 1;
        var file = _paths.Photo(number);
        var kept = new KeptPhoto(System.IO.Path.GetFileName(file), photo.TakenAt ?? _clock.GetUtcNow(),
            during.IsAskedFor, [])
        {
            Strip = KeptStrip.Of(photo.Strip)
        };
        var before = _index;
        // Named before it is there, so the cleaning knows each photo of ours even after a crash in between.
        Write(before with { NoticedBy = before.NoticedBy | during.By, Photos = [.. before.Photos, kept] });
        try
        {
            Save(file, photo.Jpeg.Span);
        }
        catch (Exception)
        {
            Write(before);
            throw;
        }

        _places[photo.CaptureSequence] = number - 1;
        // The story comes after the photo, so on a full disk it takes no photo's room.
        if (!_isStoryWhole || _index.NoticedBy != before.NoticedBy) WriteStory();
        return number;
    }

    /// <summary>
    /// The number of the same picture that is here already, which then stands for this one too; none when it is new.
    /// </summary>
    private int? TryJoin(EyePhoto photo, PhotoEvent during)
    {
        // An open camera answers an ask with a picture that is among its own of every half second too, and no two
        // pictures of one camera have the same time.
        var place = photo.TakenAt is { } at ? _index.Photos.ToList().FindLastIndex(one => one.TakenAt == at) : -1;
        if (place < 0) return null;

        _places[photo.CaptureSequence] = place;
        var here = _index.Photos[place];
        if (during.IsAskedFor && !here.AskedFor)
        {
            KeptPhoto[] photos = [.. _index.Photos];
            photos[place] = here with { AskedFor = true };
            Write(_index with { Photos = photos });
        }

        return place + 1;
    }

    /// <summary>Makes this photo's file, which has its own name only once it is whole.</summary>
    private void Save(string path, ReadOnlySpan<byte> jpeg)
    {
        var saving = _paths.SavingOf(path);
        try
        {
            using (var file = new FileStream(saving, FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 0))
                file.Write(jpeg);
            // It takes no other file's place: one that was there already isn't ours.
            File.Move(saving, path, overwrite: false);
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

    /// <summary>The photo with this number in the camera's order; none when it isn't here.</summary>
    public PhotoFile? Find(long capture) =>
        _places.TryGetValue(capture, out var place) ? new PhotoFile(Path, place + 1) : null;

    /// <summary>Writes the index as this makes it, and leaves it as it is when this gives none.</summary>
    public void Change(Func<KeptEvent, KeptEvent?> change)
    {
        if (change(_index) is { } next) Write(next);
    }

    /// <summary>
    /// Does the same in an event of before this one, in its folder. One that is gone or can't be read gets nothing.
    /// </summary>
    public static void ChangeEarlier(string folder, Func<KeptEvent, KeptEvent?> change)
    {
        if (EventPaths.Find(folder) is not { Agents: var agents }) return;

        if (EventPlace.Try(() => KeptEvent.Read(agents)) is { } kept) change(kept)?.Write(agents, isFirst: false);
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
        WriteStory();
    }

    /// <summary>Writes which photos of the event were lost, beside those that are here.</summary>
    public void NoteLost(IReadOnlyList<PhotoLoss> losses) =>
        Write(_index with { Lost = [.. _index.Lost, .. losses] });

    /// <summary>
    /// Writes the scene of a look beside its photo. One of a photo that isn't here, or of an event that was cleared
    /// away, is left out.
    /// </summary>
    public void KeepScene(PhotoScene scene)
    {
        if (_places.TryGetValue(scene.CaptureSequence, out var place) && KeptEvent.LiesIn(_paths.Agents))
            _scenes.Add(scene, _index.Photos[place].File);
    }

    /// <summary>Writes the story as it stands now. When it can't be, the next photo tries it again.</summary>
    private void WriteStory() => _isStoryWhole = StoryFile.TryWrite(_paths, _index, _clock.LocalTimeZone);

    private void Write(KeptEvent next)
    {
        next.Write(_paths.Agents, isFirst: false);
        _index = next;
    }
}

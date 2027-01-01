using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Bench.Cli.Photos.Keeping.Sorting;

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>
/// All events kept under one folder, held to their days and their room: the empty photos go first, then the copies and
/// strips, then whole events, the oldest first. Only what the program put there is ever counted or deleted.
/// </summary>
/// <param name="root">The folder that holds a folder for each day.</param>
/// <param name="stay">How long an event stays.</param>
/// <param name="room">How many bytes they may take together.</param>
/// <param name="clock">The time now, and the person's zone, which the folders are named in.</param>
internal sealed class EventShelf(string root, TimeSpan stay, long room, TimeProvider clock)
{
    private readonly EmptyPhotos _empties = new(root);

    /// <summary>What all of them took when they were last counted, and what was added since.</summary>
    private long? _taken;

    /// <summary>What was put beside the photos since, by another thread.</summary>
    private long _beside;

    /// <summary>Held while an event is deleted, and while a file gets its place in one.</summary>
    private readonly Lock _gate = new();

    /// <summary>
    /// Gives this file its name beside its photo and counts it. When the photo was cleared away it gets none.
    /// </summary>
    /// <param name="saving">Where it was written.</param>
    /// <param name="path">What it is to be called.</param>
    /// <param name="photo">The photo it belongs to.</param>
    public void TryPut(string saving, string path, string photo)
    {
        lock (_gate)
        {
            if (!File.Exists(photo)) return;

            File.Move(saving, path, overwrite: true);
        }

        Interlocked.Add(ref _beside, new FileInfo(path).Length);
    }

    /// <summary>Does this while no file gets its place beside a photo.</summary>
    public void Hold(Action move)
    {
        lock (_gate) move();
    }

    /// <summary>
    /// Makes room for this many bytes more, and says whether there is. It never touches the event that is open.
    /// </summary>
    public bool TryMakeRoom(long bytes, string? open)
    {
        // Counting them all takes a while, so it is done only when the room may be too small.
        _taken += Interlocked.Exchange(ref _beside, 0);
        if (_taken is not { } taken || taken + bytes > room) taken = Clean(open, bytes);
        if (taken + bytes > room) return false;

        _taken = taken + bytes;
        return true;
    }

    /// <summary>Deletes what is too old or too much, and gives how many bytes stay.</summary>
    /// <param name="open">The event that is being written, which stays whatever its age.</param>
    /// <param name="wanted">How many bytes have to fit besides.</param>
    public long Clean(string? open, long wanted = 0)
    {
        // What comes in while they are counted may count twice, until the next time.
        Interlocked.Exchange(ref _beside, 0);
        var (events, empties) = (List(), _empties.List());
        var taken = events.Sum(one => one.Bytes) + empties.Sum(file => file.Length);
        taken -= DeleteEmpty(empties, taken + wanted - room);
        var oldest = clock.GetLocalNow().DateTime - stay;
        var others = events.Where(one => one.Paths.Folder != open).ToLookup(one => one.Name.Began < oldest);
        foreach (var one in others[true])
            if (TryDelete(one))
                taken -= one.Bytes;

        // A damaged one isn't counted, so deleting it early would make no room.
        FoundEvent[] whole = [.. others[false].Where(one => one.IsWhole)];
        // First what the photos can do without, and only then an event with its photos.
        for (var at = 0; at < whole.Length && taken + wanted > room; at++)
        {
            var freed = DeleteCopies(whole[at], taken + wanted - room);
            whole[at] = whole[at] with { Bytes = whole[at].Bytes - freed };
            taken -= freed;
        }

        foreach (var one in whole.TakeWhile(_ => taken + wanted > room))
            if (TryDelete(one))
                taken -= one.Bytes;

        _taken = taken;
        return taken;
    }

    /// <summary>
    /// Deletes what lies beside this event's photos, one folder after the other until this much is free, and gives how
    /// many bytes that was. The photos and all that is known of them stay.
    /// </summary>
    private long DeleteCopies(FoundEvent one, long needed)
    {
        lock (_gate)
        {
            var freed = 0L;
            // Looked at once more, since a strip may have come in since all were counted.
            var now = EventPlace.Try(() => FoundEvent.Read(one.Name, one.Paths.Folder));
            var files = now is { IsWhole: true } ? now.Files : [];
            foreach (var folder in one.Paths.Spare.TakeWhile(_ => freed < needed))
                freed += files.Where(file => Path.GetDirectoryName(file) == folder).Sum(TryFree);
            return freed;
        }
    }

    /// <summary>Deletes this file and gives what it took: nothing when somebody has it open, so it stays.</summary>
    private static long TryFree(string path)
    {
        try
        {
            var bytes = new FileInfo(path).Length;
            File.Delete(path);
            return bytes;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return 0;
        }
    }

    /// <summary>Deletes the empty photos whose day is over, and more while there is too much.</summary>
    /// <param name="empties">All of them, the one put away longest ago first.</param>
    /// <param name="tooMuch">How many bytes have to go.</param>
    /// <returns>How many bytes went.</returns>
    private long DeleteEmpty(IReadOnlyList<FileInfo> empties, long tooMuch)
    {
        var gone = 0L;
        var oldest = clock.GetUtcNow().UtcDateTime - EmptyPhotos.Stay;
        foreach (var file in empties)
        {
            if (file.LastWriteTimeUtc > oldest && gone >= tooMuch) break;

            // Asked first, since a deleted file has no length.
            var bytes = file.Length;
            if (EmptyPhotos.TryDelete(file)) gone += bytes;
        }

        return gone;
    }

    /// <summary>Every event of ours, the oldest first. What can't be looked into now waits for a later time.</summary>
    private List<FoundEvent> List() =>
    [
        .. EventPlace.ListIn(root)
            .Select(place => EventPlace.Try(() => FoundEvent.Read(place.Name, place.Path))).OfType<FoundEvent>()
    ];

    /// <summary>
    /// Deletes this event's own files, and its folder once that is empty. One that somebody has open stays until a
    /// later time.
    /// </summary>
    private bool TryDelete(FoundEvent one)
    {
        lock (_gate)
        {
            try
            {
                // Looked at once more, since a strip may have come in since all were counted.
                var files = FoundEvent.Read(one.Name, one.Paths.Folder)?.Files ?? [];
                foreach (var file in files) File.Delete(file);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                return false;
            }

            RemoveEmpty(one.Paths);
            return true;
        }
    }

    /// <summary>Takes away those folders of this event that nothing is in, and its day with its last event.</summary>
    public static void RemoveEmpty(EventPaths paths)
    {
        foreach (var folder in paths.Folders) EmptyFolder.TryRemove(folder);
        if (EmptyFolder.TryRemove(paths.Folder)) EmptyFolder.TryRemove(Path.GetDirectoryName(paths.Folder)!);
    }
}

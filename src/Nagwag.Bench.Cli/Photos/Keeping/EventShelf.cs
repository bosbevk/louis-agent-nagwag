using Nagwag.Bench.Cli.Photos.Keeping.Finding;

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>
/// All events kept under one folder, held to their days and their room: whole events go, the oldest first. The folder
/// may hold a person's own files too, so only what the program put there is ever counted or deleted.
/// </summary>
/// <param name="root">The folder that holds a folder for each day.</param>
/// <param name="stay">How long an event stays.</param>
/// <param name="room">How many bytes they may take together.</param>
/// <param name="clock">The time now, and the person's zone, which the folders are named in.</param>
internal sealed class EventShelf(string root, TimeSpan stay, long room, TimeProvider clock)
{
    /// <summary>What all of them took when they were last counted, and what was added since.</summary>
    private long? _taken;

    /// <summary>
    /// Makes room for this many bytes more, and says whether there is. It never touches the event that is open.
    /// </summary>
    public bool TryMakeRoom(long bytes, string? open)
    {
        // Counting them all takes a while, so it is done only when the room may be too small.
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
        var events = List();
        var taken = events.Sum(one => one.Bytes);
        var oldest = clock.GetLocalNow().DateTime - stay;
        foreach (var one in events.Where(one => one.Paths.Folder != open))
        {
            var isOld = one.Name.Began < oldest;
            if (!isOld && taken + wanted <= room) break;
            // A damaged one isn't counted, so deleting it early would make no room.
            if (!isOld && !one.IsWhole) continue;
            if (TryDelete(one)) taken -= one.Bytes;
        }

        _taken = taken;
        return taken;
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
    private static bool TryDelete(FoundEvent one)
    {
        try
        {
            foreach (var file in one.Files) File.Delete(file);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        foreach (var folder in one.Paths.Folders) EmptyFolder.TryRemove(folder);
        // The day goes with its last event.
        if (EmptyFolder.TryRemove(one.Paths.Folder))
            EmptyFolder.TryRemove(Path.GetDirectoryName(one.Paths.Folder)!);
        return true;
    }
}

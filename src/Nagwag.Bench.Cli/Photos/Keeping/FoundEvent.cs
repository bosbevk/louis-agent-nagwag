using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>An event's folder as it was found on the disk, with those of its files that are ours to delete.</summary>
/// <param name="Name">The day and time it is named after.</param>
/// <param name="Paths">Where its files lie.</param>
/// <param name="IsWhole">Whether its index could be read. One with a damaged index goes for its age alone.</param>
/// <param name="Files">The files of ours in it, in the order they are deleted.</param>
/// <param name="Bytes">What all of those take; nothing when the index is damaged.</param>
internal sealed record FoundEvent(EventName Name, EventPaths Paths, bool IsWhole, IReadOnlyList<string> Files,
    long Bytes)
{
    /// <summary>Looks into a folder with such a name. None when no index of an event is in it.</summary>
    /// <exception cref="IOException">The folder or its index can't be read now, so it isn't called damaged.</exception>
    public static FoundEvent? Read(EventName name, string path)
    {
        if (EventPaths.Find(path) is not { } paths) return null;

        // An index somebody changed can't point at another file, since only names of our own are listed.
        var read = KeptEvent.Read(paths.Agents);
        var kept = paths.ListOurs(read?.Photos.Count).ToList();
        string[] files = [.. kept.Select(file => file.FullName)];
        if (read is null) return new FoundEvent(name, paths, IsWhole: false, files, Bytes: 0);

        // The index goes last, so an event that is half gone is still known as ours.
        return new FoundEvent(name, paths, IsWhole: true, [.. files, paths.SavingOf(paths.Index), paths.Index],
            kept.Append(new FileInfo(paths.Index)).Sum(file => file.Length));
    }
}

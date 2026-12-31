using Nagwag.Bench.Cli.Photos.Keeping.Index;

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>An event's folder as it was found on the disk, with those of its files that are ours to delete.</summary>
/// <param name="Name">The day and time it is named after.</param>
/// <param name="Path">Its full path.</param>
/// <param name="IsWhole">Whether its index could be read. One with a damaged index goes for its age alone.</param>
/// <param name="Files">The files of ours in it, in the order they are deleted.</param>
/// <param name="Bytes">What its index, its photos and its scene take; nothing when the index is damaged.</param>
internal sealed record FoundEvent(EventName Name, string Path, bool IsWhole, IReadOnlyList<string> Files, long Bytes)
{
    /// <summary>Looks into a folder with such a name. None when no index of an event is in it.</summary>
    /// <exception cref="IOException">The folder or its index can't be read now, so it isn't called damaged.</exception>
    public static FoundEvent? Read(EventName name, string path)
    {
        var index = System.IO.Path.Combine(path, KeptEvent.FileName);
        if (!File.Exists(index)) return null;

        string[] scene = [.. SceneFile.All.Select(file => System.IO.Path.Combine(path, file)).Where(File.Exists)];
        if (KeptEvent.Read(path) is not { } read)
        {
            return new FoundEvent(name, path, IsWhole: false, [.. ListPhotos(path, EventFolder.MostPhotos), .. scene],
                Bytes: 0);
        }

        string[] files = [.. ListPhotos(path, read.Photos.Count), .. scene];
        // The index goes last, so an event that is half gone is still known as ours.
        return new FoundEvent(name, path, IsWhole: true,
            [.. files, System.IO.Path.Combine(path, KeptEvent.SavingName), index],
            files.Append(index).Sum(SizeOf));
    }

    /// <summary>
    /// The photos in it by the names we give ourselves, half written ones too. An index somebody changed can't point at
    /// another file.
    /// </summary>
    private static string[] ListPhotos(string path, int most) =>
    [
        .. Enumerable.Range(1, most)
            .SelectMany(number => new[] { EventFolder.NameOf(number), EventFolder.SavingNameOf(number) })
            .Select(file => System.IO.Path.Combine(path, file)).Where(File.Exists)
    ];

    private static long SizeOf(string file) => new FileInfo(file).Length;
}

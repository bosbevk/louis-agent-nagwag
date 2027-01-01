using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Storage.Closing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Sorting;

/// <summary>
/// The folder of the photos with nothing on them, under the day and time of their event. Each lies there for a day, so
/// a person can still look through them.
/// </summary>
/// <param name="root">The folder of all events, which it lies in.</param>
internal sealed class EmptyPhotos(string root)
{
    /// <summary>How long a photo lies there before it is deleted.</summary>
    public static readonly TimeSpan Stay = TimeSpan.FromDays(1);

    /// <summary>No day's name, so whoever looks through the events never looks in here.</summary>
    private readonly string _place = Path.Combine(root, "empty-photos");

    /// <summary>Makes the folder, closed to everybody else.</summary>
    /// <exception cref="IOException">It can't be made, or not closed.</exception>
    public void Prepare() => PrivateFolder.Make(_place);

    /// <summary>Moves this file of an event here. One that isn't there any more is left out.</summary>
    /// <param name="file">The photo or strip.</param>
    /// <param name="eventFolder">The folder of its event.</param>
    /// <param name="at">When it was put away.</param>
    /// <exception cref="IOException">It can't be moved now.</exception>
    public void Put(string file, string eventFolder, DateTimeOffset at)
    {
        if (!File.Exists(file)) return;

        var folder = FindFolder(eventFolder);
        if (PrivateFolder.IsLink(Path.GetDirectoryName(folder)!) || PrivateFolder.IsLink(folder))
            throw new IOException();

        Directory.CreateDirectory(folder);
        // The file itself says since when it lies here, so the cleaning needs no index for it.
        File.SetLastWriteTimeUtc(file, at.UtcDateTime);
        File.Move(file, Path.Combine(folder, Path.GetFileName(file)), overwrite: false);
    }

    /// <summary>Moves this file back to its event, if it is still here.</summary>
    /// <param name="file">Where it lay in its event.</param>
    /// <param name="eventFolder">The folder of its event.</param>
    /// <exception cref="IOException">It can't be moved now.</exception>
    public void TakeBack(string file, string eventFolder)
    {
        var folder = FindFolder(eventFolder);
        var here = new FileInfo(Path.Combine(folder, Path.GetFileName(file)));
        if (here is not { Exists: true, LinkTarget: null }) return;

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        here.MoveTo(file, overwrite: false);
        RemoveEmpty(folder);
    }

    /// <summary>
    /// Every file of ours in here, the one put away longest ago first. What can't be looked into is left.
    /// </summary>
    public IReadOnlyList<FileInfo> List()
    {
        var places = EventPlace.Try(() => EventPlace.ListIn(_place)) ?? [];
        return [.. places.SelectMany(place => EventPlace.Try(() => ListFolder(place.Path)) ?? [])
            .OrderBy(file => file.LastWriteTimeUtc)];
    }

    /// <summary>
    /// Deletes this one for good, and its folders once they are empty. False when somebody has it open.
    /// </summary>
    public static bool TryDelete(FileInfo file)
    {
        try
        {
            file.Delete();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }

        RemoveEmpty(file.DirectoryName!);
        return true;
    }

    private static FileInfo[] ListFolder(string folder) =>
    [
        .. new DirectoryInfo(folder).EnumerateFiles()
            .Where(file => file.LinkTarget is null && EventPaths.IsPhotoOrStrip(file.Name))
    ];

    /// <summary>Takes away this event's folder here, its day and the whole place, each once nothing is in it.</summary>
    private static void RemoveEmpty(string folder)
    {
        var day = Path.GetDirectoryName(folder)!;
        if (EmptyFolder.TryRemove(folder) && EmptyFolder.TryRemove(day))
            EmptyFolder.TryRemove(Path.GetDirectoryName(day)!);
    }

    private string FindFolder(string eventFolder) => Path.Combine(_place, Path.GetRelativePath(root, eventFolder));
}

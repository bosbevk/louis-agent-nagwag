using Nagwag.Bench.Cli.Photos.Keeping.Failures;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Late;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Bench.Cli.Photos.Keeping.Writing;

/// <summary>The event that goes on, in its folder, if any. Only the one worker that writes may use it.</summary>
/// <param name="root">The folder of all events.</param>
/// <param name="shelf">What holds all events to their room.</param>
/// <param name="models">The names of the two agents' models, for the index.</param>
/// <param name="clock">The time now and the person's zone.</param>
internal sealed class OpenEvent(string root, EventShelf shelf, (string Looking, string Manager) models,
    TimeProvider clock)
{
    /// <summary>Its folder; none before the first photo.</summary>
    public EventFolder? Folder { get; private set; }

    /// <summary>When it began; none without a folder.</summary>
    public DateTimeOffset? At { get; private set; }

    /// <summary>Writes this photo into its event, which begins with it when none goes on, and says where.</summary>
    /// <exception cref="IOException">There is no room, or the disk takes no photo.</exception>
    public PhotoFile Write(PhotoEvent during, EyePhoto photo)
    {
        if (At != during.At || Folder is { IsOver: true }) Close();
        // A visit that fills all the room by itself goes on in a new folder, and its oldest photos make way.
        if (!shelf.TryMakeRoom(photo.Jpeg.Length, Folder?.Path))
        {
            Close();
            if (!shelf.TryMakeRoom(photo.Jpeg.Length, open: null)) throw DiskFault.MakeFull();
        }

        var about = new KeptEvent(during.At, during.By, models.Looking, models.Manager, []) { Told = [] };
        Folder ??= EventFolder.Create(root, about, clock);
        At = during.At;
        return new PhotoFile(Folder.Path, Folder.Add(photo, during));
    }

    /// <summary>Writes what became known of photos after they were kept, each by its number in that event.</summary>
    public void NoteLater(string folder, IEnumerable<(int Number, LateNote Note)> notes) =>
        Change(folder, kept => kept.With(notes));

    /// <summary>
    /// Changes the index of an earlier event, or of the one that goes on, whose folder writes its own. One that was
    /// cleared away gets nothing.
    /// </summary>
    public void Change(string folder, Func<KeptEvent, KeptEvent?> change)
    {
        if (Folder is { } open && Path.GetFullPath(open.Path) == Path.GetFullPath(folder)) open.Change(change);
        else EventFolder.ChangeEarlier(folder, change);
    }

    private void Close() => (Folder, At) = (null, null);
}

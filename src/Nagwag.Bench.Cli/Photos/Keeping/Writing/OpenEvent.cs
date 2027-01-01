using Nagwag.Bench.Cli.Photos.Keeping.Beside;
using Nagwag.Bench.Cli.Photos.Keeping.Failures;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Late;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Bench.Cli.Photos.Keeping.Writing;

/// <summary>The event that goes on, in its folder, if any. Only the one worker that writes may use it.</summary>
/// <param name="root">The folder of all events.</param>
/// <param name="shelf">What holds all events to their room.</param>
/// <param name="copies">Draws the copies with boxes, beside the writing.</param>
/// <param name="models">The names of the two agents' models, for the index.</param>
/// <param name="clock">The time now and the person's zone.</param>
internal sealed class OpenEvent(string root, EventShelf shelf, EventCopies copies,
    (string Looking, string Manager) models, TimeProvider clock)
{
    /// <summary>The event before it, which knows the scenes it has, so a late one joins them.</summary>
    private EventFolder? _before;

    /// <summary>Whether the person wants only people, cars and animals kept, which each event says of itself.</summary>
    public bool KeepsOnlyFinds { get; init; }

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

        var about = new KeptEvent(during.At, during.By, models.Looking, models.Manager, [])
        {
            Told = [],
            KeepsOnlyFinds = KeepsOnlyFinds
        };
        Folder ??= EventFolder.Create(root, about, clock);
        At = during.At;
        return new PhotoFile(Folder.Path, Folder.Add(photo, during));
    }

    /// <summary>
    /// Writes what was read beside its photo, in whichever event that lies, and has its boxes drawn if that may change
    /// them.
    /// </summary>
    /// <param name="capture">The photo's number in the camera's order.</param>
    /// <param name="file">Where the photo lies; none when only its number can say so.</param>
    /// <param name="reading">What was read; none when it was only searched for people.</param>
    /// <param name="found">What was found in it before; none when this reading says nothing of that.</param>
    public void Note(long capture, PhotoFile? file, KeptReading? reading, FoundInPhoto? found)
    {
        if ((file ?? Folder?.Find(capture)) is not { } its) return;

        KeptEvent? written = null;
        Change(its.Folder, kept => written = kept.With(its.Number, reading, found));
        if (written is not null && (found is not null || reading?.Story is not null))
            copies.Draw(its, written.Photos[its.Number - 1]);
    }

    /// <summary>Writes a line the person read about this photo, in the index and the story of its own event.</summary>
    /// <param name="line">The line, with no photo's number yet.</param>
    /// <param name="capture">The photo's number in the camera's order.</param>
    /// <param name="file">Where the photo lies; none when only its number can say so.</param>
    public void NoteTold(KeptLine line, long capture, PhotoFile? file)
    {
        if (file is null || IsOpen(file.Folder))
        {
            Folder?.NoteTold(line, capture);
            return;
        }

        KeptEvent? written = null;
        var its = line with { Photo = file.Number };
        Change(file.Folder, kept => written = kept with { Told = [.. kept.Told ?? [], its] });
        // Nothing was written into an event that was cleared away, so it gets no story either.
        if (written is not null) StoryFile.TryWrite(EventPaths.OfNew(file.Folder), written, clock.LocalTimeZone);
    }

    /// <summary>
    /// Writes the scene of a look into the event of its photo: the one that goes on, or the one just before it.
    /// </summary>
    public void KeepScene(PhotoScene scene)
    {
        var its = Folder?.Find(scene.CaptureSequence) is null ? _before : Folder;
        its?.KeepScene(scene);
    }

    /// <summary>
    /// Writes what became known of photos after they were kept, each by its number in that event, and has the boxes
    /// drawn of those something was found on.
    /// </summary>
    public void NoteLater(string folder, IEnumerable<(int Number, LateNote Note)> notes)
    {
        var (known, written) = (notes.ToList(), (KeptEvent?)null);
        Change(folder, kept => written = kept.With(known));
        // What the Looking agent made of people gives nothing to draw.
        foreach (var number in known.Where(one => one.Note.Found is not null).Select(one => one.Number).Distinct())
            if (written?.Photos.ElementAtOrDefault(number - 1) is { } photo)
                copies.Draw(new PhotoFile(folder, number), photo);
    }

    /// <summary>
    /// Changes the index of an earlier event, or of the one that goes on, whose folder writes its own. One that was
    /// cleared away gets nothing.
    /// </summary>
    public void Change(string folder, Func<KeptEvent, KeptEvent?> change)
    {
        if (IsOpen(folder)) Folder!.Change(change);
        else EventFolder.ChangeEarlier(folder, change);
    }

    private bool IsOpen(string folder) =>
        Folder is { } open && Path.GetFullPath(open.Path) == Path.GetFullPath(folder);

    private void Close() => (_before, Folder, At) = (Folder ?? _before, null, null);
}

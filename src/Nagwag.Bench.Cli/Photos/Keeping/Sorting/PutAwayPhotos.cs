using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Staying;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;

namespace Nagwag.Bench.Cli.Photos.Keeping.Sorting;

/// <summary>
/// Moves the photos that nothing keeps out of their event, to the folder of the empty photos, and back when something
/// turns out to be on one after all. The line in the index comes before the move, so one that broke off is finished by
/// doing it again.
/// </summary>
/// <param name="shelf">What holds all events, which lets no file get its place meanwhile.</param>
/// <param name="empties">The folder of the empty photos.</param>
/// <param name="clock">The time now.</param>
/// <param name="report">Gets what went wrong with a file. That one waits for a later time.</param>
internal sealed class PutAwayPhotos(EventShelf shelf, EmptyPhotos empties, TimeProvider clock,
    Action<Exception> report)
{
    /// <summary>
    /// Brings the files of this event where its index says they belong. One that was kept without the person's wish to
    /// keep only people, cars and animals stays as it is.
    /// </summary>
    /// <param name="folder">The event's folder.</param>
    /// <param name="mayPutAway">Whether more photos may go, or only what was begun is finished.</param>
    /// <param name="tryChange">Changes the index in this folder, and says whether that went well.</param>
    public void Settle(string folder, bool mayPutAway, Func<string, Func<KeptEvent, KeptEvent?>, bool> tryChange)
    {
        try
        {
            if (EventPaths.Find(folder) is not { IsOfBefore: false } paths) return;
            if (KeptEvent.Read(paths.Agents) is not { KeepsOnlyFinds: true } kept) return;

            if (mayPutAway && kept.Photos.Any(IsToGo))
            {
                empties.Prepare();
                if (!tryChange(folder, found => kept = Mark(found))) return;
            }

            shelf.Hold(() => Move(paths, kept));
            if (kept.Photos.Any(photo => photo.PutAwayAt is not null && !photo.IsEmpty()))
                tryChange(folder, found => NoteBack(found, paths));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            report(failure);
        }
    }

    private static bool IsToGo(KeptPhoto photo) => photo.IsEmpty() && photo.PutAwayAt is null;

    private KeptEvent Mark(KeptEvent kept)
    {
        var now = clock.GetUtcNow();
        return kept with
        {
            Photos = [.. kept.Photos.Select(photo => IsToGo(photo) ? photo with { PutAwayAt = now } : photo)]
        };
    }

    /// <summary>Moves each file that isn't where it belongs. One that can't be moved holds up no other.</summary>
    private void Move(EventPaths paths, KeptEvent kept)
    {
        List<Exception?> failures = [];
        foreach (var (at, photo) in kept.Photos.Index().Where(one => one.Item.PutAwayAt is not null))
        {
            var number = at + 1;
            failures.Add(TryMove(paths, paths.Photo(number), photo.IsEmpty() ? photo.PutAwayAt : null));
            failures.Add(TryMove(paths, paths.Strip(number), kept.FindStripPutAway(number)));
            if (photo.IsEmpty()) failures.Add(TryDelete(paths.WithBoxes(number)));
        }

        if (failures.Find(failure => failure is not null) is { } first) report(first);
    }

    /// <summary>Puts this file away as of then, or takes it back when there is no such time.</summary>
    private Exception? TryMove(EventPaths paths, string file, DateTimeOffset? putAwayAt) => Try(() =>
    {
        if (putAwayAt is { } at) empties.Put(file, paths.Folder, at);
        else empties.TakeBack(file, paths.Folder);
    });

    /// <summary>The copy shows the photo itself, so it doesn't stay behind.</summary>
    private static Exception? TryDelete(string copy) => Try(() =>
    {
        if (File.Exists(copy)) File.Delete(copy);
    });

    private static Exception? Try(Action work)
    {
        try
        {
            work();
            return null;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return failure;
        }
    }

    /// <summary>The event in which every photo that is back is no longer put away; none when none is back.</summary>
    private static KeptEvent? NoteBack(KeptEvent kept, EventPaths paths)
    {
        KeptPhoto[] photos =
        [
            .. kept.Photos.Select((photo, at) => photo.PutAwayAt is not null && !photo.IsEmpty() &&
                                                 File.Exists(paths.Photo(at + 1))
                ? photo with { PutAwayAt = null }
                : photo)
        ];
        return photos.SequenceEqual(kept.Photos) ? null : kept with { Photos = photos };
    }
}

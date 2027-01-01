using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

/// <summary>
/// Has the person finder look at a kept photo that opens now, when it gave no answer as the photo was taken. One it
/// found nothing on then has its answer, and isn't looked at again.
/// </summary>
/// <param name="finder">What looks.</param>
/// <param name="clock">The time.</param>
internal sealed class LateLook(ISpotter finder, TimeProvider clock)
{
    /// <summary>The longest the person waits for it, for all the photos that open together.</summary>
    public static TimeSpan Longest { get; } = TimeSpan.FromSeconds(3);

    /// <summary>These photos, with what it finds now. One it can't look at in time stays as it is.</summary>
    /// <param name="photos">The photos that open.</param>
    /// <param name="pictures">Where what it finds is kept.</param>
    /// <param name="stop">The person's own stop.</param>
    public async Task<IReadOnlyList<FoundPhoto>> LookAsync(IReadOnlyList<FoundPhoto> photos, IKeptPictures pictures,
        CancellationToken stop)
    {
        using var limit = new CancellationTokenSource(Longest, clock);
        using var ended = CancellationTokenSource.CreateLinkedTokenSource(stop, limit.Token);
        List<FoundPhoto> all = [];
        foreach (var photo in photos)
        {
            var found = photo.Sight is null ? await TryFindAsync(photo, ended.Token) : null;
            stop.ThrowIfCancellationRequested();
            all.Add(found is null ? photo : await Task.Run(() => pictures.NoteFound(photo, found), stop));
        }

        return all;
    }

    /// <summary>What it finds on this photo; none when it can't look, or not in time.</summary>
    private async Task<FoundInPhoto?> TryFindAsync(FoundPhoto one, CancellationToken ended)
    {
        if (ended.IsCancellationRequested) return null;

        try
        {
            var asked = new PhotoToSpot(one.Photo.CaptureSequence, one.Photo.ToPictureToRead(), one.Photo.TakenAt);
            // A look inside a native library may not hear the stop, and the person waits no longer for that.
            var answer = await finder.LookAsync(asked, ended).WaitAsync(ended);
            return answer is Spotted spotted ? FoundInPhoto.Of(spotted) : null;
        }
        catch (Exception)
        {
            // The photo opens without boxes, which is all that is lost.
            return null;
        }
    }
}

using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Packs.Watch.Movements.Keeping;

/// <summary>
/// Keeps each photo of a watch as it comes in, and those a person asks for. None of the calls may wait for a disk or
/// throw, since quiet can't begin while a photo is handed over.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public interface IPhotoKeeper
{
    /// <summary>
    /// Keeps this photo, as it was taken, with the event it belongs to. Each photo comes once, and the answer comes
    /// when it is on the disk, or with why it never will be.
    /// </summary>
    Task<LossCause?> KeepAsync(PhotoEvent during, EyePhoto photo);

    /// <summary>The file that has this very photo by now; none while it isn't there or nobody keeps it.</summary>
    string? FindFile(EyePhoto photo) => null;

    /// <summary>Keeps what the Looking agent read in a photo that was kept before.</summary>
    void NoteRead(WatchPhotoRead read);

    /// <summary>
    /// Keeps what the person finder made of a photo that was kept before, also that it looked and found nothing. It
    /// may come long after the photo's event, and with a copy of the photo.
    /// </summary>
    void NoteFound(EyePhoto photo, FoundInPhoto found)
    {
    }

    /// <summary>Keeps the scene of the visit after a look at a photo that was kept before.</summary>
    void KeepScene(PhotoScene scene);

    /// <summary>Keeps which photos of this event were lost, and why.</summary>
    void NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses);

    /// <summary>Keeps a line the person read about the event that goes on.</summary>
    void NoteTold(ToldLine line)
    {
    }

    /// <summary>What was kept, for whoever looks something up in it; none where that can't be done.</summary>
    IKeptEvents? Events => null;

    /// <summary>The photos that were kept, for the person's screen and the Looking agent; none likewise.</summary>
    IKeptPictures? Pictures => null;
}

using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Keeping;

/// <summary>
/// Keeps the photos a watch passes to the Looking agent, and those a person asks for. Whoever took one goes on right
/// after each call, so none may wait for a disk or throw.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public interface IPhotoKeeper
{
    /// <summary>Keeps this photo, as it was taken, with the event it belongs to. Each photo comes once.</summary>
    void Keep(PhotoEvent during, EyePhoto photo);

    /// <summary>Keeps what the Looking agent read in a photo that was kept before.</summary>
    void NoteRead(WatchPhotoRead read);

    /// <summary>Keeps the scene of the visit after a look at a photo that was kept before.</summary>
    void KeepScene(PhotoScene scene);
}

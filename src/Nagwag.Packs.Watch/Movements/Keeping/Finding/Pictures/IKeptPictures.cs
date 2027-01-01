using Nagwag.Packs.Watch.Movements.Recording.Finds;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

/// <summary>
/// The photos kept on this computer, for the person's own screen and the Looking agent alone. The AI in the chat never
/// gets one, only the words that go with it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public interface IKeptPictures
{
    /// <summary>The photos that fit, oldest first: a few of each moment, and no more than fit on one page.</summary>
    FoundPhotos Find(PhotoSearch search, CancellationToken cancellationToken);

    /// <summary>Keeps what was found on this photo only now, and gives the photo with it.</summary>
    FoundPhoto NoteFound(FoundPhoto photo, FoundInPhoto found) => photo;
}

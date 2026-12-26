namespace Nagwag.Bench.Cli.Photos.Viewing;

/// <summary>The program on this computer that a person looks at pictures with.</summary>
public interface IPhotoViewer
{
    /// <summary>Whether a photo can be opened on this computer.</summary>
    bool CanOpen { get; }

    /// <summary>
    /// Opens the photo in this file, and says whether a viewer took it. Nobody knows whether the person has seen it.
    /// </summary>
    /// <param name="photo">The full path of a file this program wrote itself.</param>
    bool TryOpen(string photo);
}

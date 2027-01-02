using Nagwag.Bench.Cli.Photos;
using Nagwag.Packs.Watch.Movements.Keeping;

namespace Nagwag.Bench.Testing.Photos;

/// <summary>
/// Where a chat of the tests' own keeps and opens its photos: the bench's real photo folder, in a temporary place that
/// stands in for the person's own, and a viewer that opens no window. It all goes once it is let go.
/// </summary>
public sealed class PretendPhotos : IDisposable
{
    private readonly string _place = Directory.CreateTempSubdirectory("pretend-photos-").FullName;

    /// <summary>A place where photos can be kept, unless the computer isn't to say where that is.</summary>
    public PretendPhotos(bool hasAPlace = true) =>
        Folder = PhotoFolder.Open(hasAPlace ? _place : null, leavesItsPhotos: false, TimeProvider.System);

    /// <summary>The bench's own folder for them.</summary>
    public PhotoFolder Folder { get; }

    /// <summary>What they are opened with.</summary>
    public PretendViewer Viewer { get; } = new();

    /// <summary>What keeps the photos of the watch; none keeps none.</summary>
    public IPhotoKeeper? Keeper { get; init; }

    /// <summary>The full path of the place they are kept in.</summary>
    public string Place => _place;

    /// <summary>The full path of every file that is kept now.</summary>
    public IReadOnlyList<string> Kept => Directory.GetFiles(_place, "*", SearchOption.AllDirectories);

    /// <summary>Closes the folder as the end of a chat does, and takes the place away.</summary>
    public void Dispose()
    {
        Folder.Dispose();
        Directory.Delete(_place, recursive: true);
    }
}

using System.Collections.Concurrent;
using Nagwag.Bench.Cli.Photos.Viewing;

namespace Nagwag.Bench.Testing.Photos;

/// <summary>
/// A picture viewer that opens no window. It reads each photo it is given, as a real one would, and keeps what it read.
/// </summary>
public sealed class PretendViewer : IPhotoViewer
{
    private readonly ConcurrentQueue<ViewedPhoto> _given = [];

    /// <summary>Every photo it was given, in order, whether or not it took it.</summary>
    public IReadOnlyCollection<ViewedPhoto> Given => _given;

    /// <summary>Whether this computer opens photos at all; it does until a test says otherwise.</summary>
    public bool CanOpen { get; set; } = true;

    /// <summary>Whether it takes the photos it is given; it does until a test says otherwise.</summary>
    public bool Takes { get; set; } = true;

    /// <inheritdoc />
    public bool TryOpen(string photo)
    {
        // Read as a viewer opens a file: others may read it meanwhile, but not write.
        using var file = new FileStream(photo, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var read = new MemoryStream();
        file.CopyTo(read);
        _given.Enqueue(new ViewedPhoto(photo, read.ToArray()));
        return Takes;
    }
}

using System.Collections.Concurrent;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Packs.Watch.Tests.Movements.Keeping;

/// <summary>A disk that a test can fill or hold, with a note of what it was given.</summary>
internal sealed class NotedPhotos : IPhotoKeeper
{
    /// <summary>Each photo it was given, in order.</summary>
    public ConcurrentQueue<EyePhoto> Kept { get; } = new();

    /// <summary>What it was told of lost ones.</summary>
    public ConcurrentQueue<(PhotoEvent During, PhotoLoss Loss)> Lost { get; } = new();

    /// <summary>The lines it was told the person read.</summary>
    public ConcurrentQueue<ToldLine> Told { get; } = new();

    /// <inheritdoc />
    public void NoteTold(ToldLine line) => Told.Enqueue(line);

    /// <summary>What comes of a write; at once and well until a test says otherwise.</summary>
    public Func<Task<LossCause?>> Write { get; set; } = () => Task.FromResult<LossCause?>(null);

    /// <inheritdoc />
    public Task<LossCause?> KeepAsync(PhotoEvent during, EyePhoto photo)
    {
        Kept.Enqueue(photo);
        return Write();
    }

    /// <summary>What the person finder made of them.</summary>
    public ConcurrentQueue<(EyePhoto Photo, FoundInPhoto Found)> Found { get; } = new();

    /// <inheritdoc />
    public void NoteFound(EyePhoto photo, FoundInPhoto found) => Found.Enqueue((photo, found));

    /// <summary>What was read in them.</summary>
    public ConcurrentQueue<WatchPhotoRead> Reads { get; } = new();

    /// <inheritdoc />
    public void NoteRead(WatchPhotoRead read) => Reads.Enqueue(read);

    /// <inheritdoc />
    public void NoteLost(PhotoEvent during, IReadOnlyList<PhotoLoss> losses)
    {
        foreach (var loss in losses) Lost.Enqueue((during, loss));
    }

    /// <inheritdoc />
    public void KeepScene(PhotoScene scene)
    {
    }
}

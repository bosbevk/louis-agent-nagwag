using LouisAgent.Choices;
using Nagwag.Packs.Watch.Photos.Losing;

namespace Nagwag.Bench.Cli.Bar;

/// <summary>Reads the watch's own count for the bar, so the bar and the chat tell of the same photos.</summary>
/// <param name="count">The watch's count as it stands, which any thread may ask for and which never waits.</param>
internal sealed class WatchPhotoCount(Func<PhotoCount> count) : IPhotoCount
{
    /// <inheritdoc />
    public PhotoTally Read()
    {
        var photos = count();
        // A cause nobody knows is left out of the bar, where "(unknown)" would say nothing.
        var reason = photos.LastCause is { } cause and not LossCause.Unknown ? cause.Wire() : null;
        return new PhotoTally(int.CreateSaturating(photos.Taken), int.CreateSaturating(photos.Lost), reason,
            photos.MayMissMore)
        {
            NotLooked = int.CreateSaturating(photos.NotLooked)
        };
    }
}

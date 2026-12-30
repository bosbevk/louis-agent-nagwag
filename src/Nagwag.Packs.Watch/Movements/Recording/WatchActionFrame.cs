using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Recording;

/// <summary>A prior still that made it into the action collage, and the number on its tile.</summary>
public sealed record WatchActionFrame(EyePhoto Photo, long TileNumber);

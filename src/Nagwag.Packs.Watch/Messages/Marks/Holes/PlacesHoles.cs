namespace Nagwag.Packs.Watch.Messages.Marks.Holes;

/// <summary>
/// The size of the picture as the model sees it, in whose pixels it gives places, and the most other things it is told
/// it may mark.
/// </summary>
public sealed record PlacesHoles(int Width, int Height, int MostThings);

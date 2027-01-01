using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways.Following;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;

/// <summary>
/// Turns the finder's boxes into the ways people and vehicles went, over one packet of photos or over many. Sums alone:
/// no camera, no model and no clock, and nothing is kept between two calls.
/// </summary>
internal static class SeenWays
{
    /// <summary>
    /// How long somebody may be unseen and still be the same one. A walk of half-second photos has no such gap.
    /// </summary>
    private static readonly TimeSpan LongestUnseen = TimeSpan.FromSeconds(4);

    /// <summary>The way of each person and vehicle that the photos show, whoever was seen first coming first.</summary>
    /// <param name="photos">
    /// The photos in any order. One that wasn't looked at says nothing, and a time that comes twice counts once.
    /// </param>
    public static IReadOnlyList<SeenWay> Find(IEnumerable<FoundAt> photos)
    {
        List<Followed> all = [];
        foreach (var photo in photos.Where(one => one.Finds?.HasLooked is true).DistinctBy(one => one.At)
                     .OrderBy(one => one.At))
        {
            List<Followed> open = [.. all.Where(one => !one.HasLeft && photo.At - one.Last.At <= LongestUnseen)];
            all.AddRange(new BoxMatch(open, photo.At, photo.ListBoxes()).Follow());
        }

        return [.. all.Select(one => one.ToWay())];
    }
}

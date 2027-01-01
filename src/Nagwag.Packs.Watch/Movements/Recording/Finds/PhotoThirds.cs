using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Recording.Finds;

/// <summary>The left, the middle and the right of a photo, which is how a model says where something is.</summary>
internal static class PhotoThirds
{
    /// <summary>Whether a box has a part in this third of the photo.</summary>
    public static bool Reaches(ViewArea area, StorySpot spot) => spot switch
    {
        StorySpot.Left => area.Left < 1.0 / 3,
        StorySpot.Right => area.Left + area.Width > 2.0 / 3,
        StorySpot.Middle => area.Left < 2.0 / 3 && area.Left + area.Width > 1.0 / 3,
        _ => true
    };
}

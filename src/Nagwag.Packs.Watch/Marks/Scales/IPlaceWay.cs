namespace Nagwag.Packs.Watch.Marks.Scales;

/// <summary>How a model says where in a picture something is. Each way knows its own scale.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0003-provider-strategies.md">the framework's ADR 0003: provider strategies</seealso>
public interface IPlaceWay
{
    /// <summary>The scale in which it counts places in one picture.</summary>
    /// <param name="width">The width of the picture as sent.</param>
    /// <param name="height">The height of the picture as sent, a strip with it.</param>
    /// <param name="photoRows">The rows of it that are the photo itself; all of them when it has no strip.</param>
    PlaceScale ScaleFor(int width, int height, int photoRows);
}

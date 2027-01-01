using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;

/// <summary>
/// Takes the one box out of a row that jumped and came back, by the middle one of each three for every side. Whoever
/// walks on keeps every place they were in.
/// </summary>
/// <seealso href="https://en.wikipedia.org/wiki/Median_filter">Median filter</seealso>
internal static class SteadyBoxes
{
    /// <summary>The same photos with steadier boxes. There have to be three or more.</summary>
    public static IReadOnlyList<BoxPoint> Of(IReadOnlyList<BoxPoint> points)
    {
        var left = Steady([.. points.Select(point => point.Area.Left)]);
        var top = Steady([.. points.Select(point => point.Area.Top)]);
        var right = Steady([.. points.Select(point => point.Area.Left + point.Area.Width)]);
        var bottom = Steady([.. points.Select(point => point.Feet)]);
        return
        [
            .. points.Select((point, place) => point with
            {
                Area = Join(point.Area, left[place], top[place], right[place], bottom[place])
            })
        ];
    }

    private static double[] Steady(double[] side)
    {
        var steady = side.ToArray();
        for (var place = 1; place < side.Length - 1; place++)
            steady[place] = MiddleOf(side[place - 1], side[place], side[place + 1]);

        // An end has a neighbour on one side only, so the third is where the next two would have it.
        steady[0] = MiddleOf(side[0], steady[1], 2 * steady[1] - side[2]);
        steady[^1] = MiddleOf(side[^1], steady[^2], 2 * steady[^2] - side[^3]);
        return steady;
    }

    private static double MiddleOf(double one, double two, double three) =>
        Math.Max(Math.Min(one, two), Math.Min(Math.Max(one, two), three));

    /// <summary>The box of these sides, or the one there was when they make none.</summary>
    private static ViewArea Join(ViewArea area, double left, double top, double right, double bottom)
    {
        var (width, height) = (Math.Min(right, 1) - left, Math.Min(bottom, 1) - top);
        return width < ViewArea.ShortestSide || height < ViewArea.ShortestSide
            ? area
            : new ViewArea(left, top, Math.Min(width, 1 - left), Math.Min(height, 1 - top));
    }
}

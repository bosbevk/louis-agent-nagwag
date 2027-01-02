using System.Drawing;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

/// <summary>
/// Finds a place for each plate: close to whom it is of, inside the picture, over no other plate where there is room,
/// and over as little as can be of anybody.
/// </summary>
/// <param name="picture">The picture.</param>
/// <param name="figures">Where everybody is in it.</param>
internal sealed class PlateSpots(RectangleF picture, IReadOnlyList<RectangleF> figures)
{
    /// <summary>How much worse it is to lie over a plate than over a figure.</summary>
    private const float PlateWeight = 20;

    /// <summary>How much of somebody, in heights of a plate, it may lie over to be nearer its own by as much.</summary>
    private const float StepWeight = 1;

    /// <summary>How many of its heights a plate may go up or down from where it would be best.</summary>
    private const int MostSteps = 4;

    private readonly List<RectangleF> _taken = [];

    /// <summary>The place of a plate of this size for the figure in this box.</summary>
    public RectangleF Place(RectangleF figure, SizeF size)
    {
        var gap = size.Height / 8;
        var middle = figure.Left + (figure.Width - size.Width) / 2;
        PointF[] near =
        [
            new(middle, figure.Top - size.Height - gap), new(figure.Right + gap, figure.Top),
            new(figure.Left - size.Width - gap, figure.Top), new(middle, figure.Bottom + gap)
        ];
        var spots = Enumerable.Range(0, MostSteps).SelectMany(step => near.SelectMany(at => new[]
        {
            at with { Y = at.Y - step * size.Height }, at with { Y = at.Y + step * size.Height }
        }));

        // Each step away costs as much as a strip of somebody, so a plate stays near rather than clear of everybody.
        var best = spots.Select(at => Keep(new RectangleF(at, size))).MinBy(plate =>
        {
            var away = Math.Abs(plate.X - near[0].X) + Math.Abs(plate.Y - near[0].Y);
            return CountCovered(plate) + away * size.Height * StepWeight;
        });
        _taken.Add(best);
        return best;
    }

    /// <summary>The same plate moved inside the picture.</summary>
    private RectangleF Keep(RectangleF plate) => plate with
    {
        X = Math.Max(picture.Left, Math.Min(plate.X, picture.Right - plate.Width)),
        Y = Math.Max(picture.Top, Math.Min(plate.Y, picture.Bottom - plate.Height))
    };

    private float CountCovered(RectangleF plate) =>
        _taken.Sum(other => CountShared(plate, other)) * PlateWeight +
        figures.Sum(other => CountShared(plate, other));

    private static float CountShared(RectangleF one, RectangleF other)
    {
        var shared = RectangleF.Intersect(one, other);
        return shared.Width * shared.Height;
    }
}

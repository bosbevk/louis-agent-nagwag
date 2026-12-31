namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;

/// <summary>One named shape of the background.</summary>
/// <param name="Name">What it is called, in plain words, such as "garden wall".</param>
/// <param name="Role">What it is good for.</param>
/// <param name="Points">Its corners.</param>
/// <param name="Element">The SVG element that draws it.</param>
/// <param name="Attributes">That element's attributes, each one checked.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneShape(string Name, ShapeRole Role, IReadOnlyList<DrawnPoint> Points, string Element,
    IReadOnlyList<KeyValuePair<string, string>> Attributes)
{
    /// <summary>Its left edge.</summary>
    public double Left { get; } = Points.Min(point => point.X);

    /// <summary>Its right edge.</summary>
    public double Right { get; } = Points.Max(point => point.X);

    /// <summary>Where it stands on the ground: its lowest point.</summary>
    public double Foot { get; } = Points.Max(point => point.Y);

    /// <summary>Whether a point lies inside it.</summary>
    public bool Holds(DrawnPoint point)
    {
        var isInside = false;
        for (var i = 0; i < Points.Count; i++)
        {
            var (now, before) = (Points[i], Points[(i + Points.Count - 1) % Points.Count]);

            // Each side the level through the point crosses to the right of it turns the answer round.
            if (now.Y > point.Y != before.Y > point.Y &&
                point.X < (before.X - now.X) * (point.Y - now.Y) / (before.Y - now.Y) + now.X)
                isInside = !isInside;
        }

        return isInside;
    }
}

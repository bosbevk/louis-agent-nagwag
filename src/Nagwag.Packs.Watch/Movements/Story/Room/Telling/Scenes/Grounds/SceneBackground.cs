using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Messages.Scene;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;

/// <summary>
/// The place without people, animals or movable things: named shapes, drawn once. It says where somebody stands.
/// </summary>
/// <param name="Width">The drawing's width in its own units.</param>
/// <param name="Height">Its height.</param>
/// <param name="FarAbove">Feet higher in the picture than this are far away; none when the file doesn't say.</param>
/// <param name="CloseBelow">Feet lower than this are close; none when the file doesn't say.</param>
/// <param name="Shapes">The shapes, the one furthest back first.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneBackground(double Width, double Height, double? FarAbove, double? CloseBelow,
    IReadOnlyList<SceneShape> Shapes)
{
    /// <summary>How much of the width may lie between somebody and what they are next to.</summary>
    private const double WidestGap = 0.05;

    /// <summary>How much of the height their feet may differ.</summary>
    private const double MostFootApart = 0.08;

    /// <summary>From how far down a box ends at the picture's edge, so the feet may be outside it.</summary>
    private const double BottomEdge = 0.99;

    /// <summary>The most things somebody is said to be next to.</summary>
    private const int MostNextTo = 3;

    /// <summary>No drawing of the place, only a sheet in the proportions of a photo.</summary>
    public static SceneBackground Blank { get; } = new(230, 130, null, null, []);

    /// <summary>Where somebody with this box stands.</summary>
    public SceneStand FindStand(ViewArea area)
    {
        if (Shapes.Count == 0) return SceneStand.NotKnown;
        if (area.Top + area.Height >= BottomEdge) return SceneStand.NotSeen;

        var feet = new DrawnPoint((area.Left + area.Width / 2) * Width, (area.Top + area.Height) * Height);

        // The one drawn last lies on top of the others.
        var ground = Shapes.LastOrDefault(shape => shape.Role is ShapeRole.Ground && shape.Holds(feet));
        return new SceneStand(ground?.Name ?? MessageText.Format(SceneMessage.NotKnown), TellNextTo(area, feet.Y),
            FindHowFar(feet.Y));
    }

    private string TellNextTo(ViewArea area, double foot)
    {
        // A file that names no shape as a thing says nothing of what is near.
        if (Shapes.All(shape => shape.Role is not ShapeRole.Thing)) return MessageText.Format(SceneMessage.NotKnown);

        var (left, right) = (area.Left * Width, (area.Left + area.Width) * Width);
        var near = Shapes
            .Where(shape => shape.Role is ShapeRole.Thing && Math.Abs(shape.Foot - foot) <= MostFootApart * Height)
            .Select(shape => (Shape: shape, Gap: Math.Max(0, Math.Max(shape.Left - right, left - shape.Right))))
            .Where(one => one.Gap <= WidestGap * Width)
            .OrderBy(one => one.Gap).ThenBy(one => Math.Abs(one.Shape.Foot - foot))
            .Take(MostNextTo).Select(one => one.Shape.Name).ToList();
        return near.Count > 0 ? string.Join(", ", near) : MessageText.Format(SceneMessage.NothingNear);
    }

    private HowFar FindHowFar(double foot)
    {
        if (FarAbove is not { } far || CloseBelow is not { } close) return HowFar.NotKnown;
        if (foot < far) return HowFar.FarAway;

        return foot > close ? HowFar.Close : HowFar.Middle;
    }
}

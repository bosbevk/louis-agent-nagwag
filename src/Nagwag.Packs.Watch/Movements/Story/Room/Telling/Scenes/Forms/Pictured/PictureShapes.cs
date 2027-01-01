using System.Drawing;
using System.Xml.Linq;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Drawing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

/// <summary>Draws the place, a fence and each figure of the person's picture, in the background's own units.</summary>
internal sealed class PictureShapes(SceneBackground background)
{
    private const string Sky = "#dce9f3";
    private const string Ground = "#dcd6c3";

    /// <summary>The paint of clothes whose colour nobody could tell.</summary>
    private const string NotKnown = "#d5d8dc";

    /// <summary>How much white is mixed into the paint of whoever is gone.</summary>
    private const double Paler = 0.55;

    private const double PalerLetters = 0.3;

    /// <summary>The outline of a figure, as a share of the drawing's height.</summary>
    private const double OutlineShare = 0.003;

    private const int Posts = 6;

    /// <summary>The place: the person's own drawing of it, or a plain sky over a plain ground.</summary>
    /// <param name="horizon">Where the plain ground begins, as a share of the height.</param>
    public IReadOnlyList<XElement> DrawPlace(double horizon)
    {
        if (background.Shapes.Count > 0) return Canvas.MakeShapes(background);

        var (wide, high) = (background.Width, background.Height);
        return
        [
            Bodies.MakeBox(0, 0, wide, high * horizon, Sky),
            Bodies.MakeBox(0, high * horizon, wide, high * (1 - horizon), Ground)
        ];
    }

    /// <summary>A fence across the third it was seen in, on the plain ground's far edge.</summary>
    public XElement DrawFence(SceneThing fence, double horizon)
    {
        var third = background.Width / 3;
        var left = fence.Place.Spot switch
        {
            StorySpot.Left => 0,
            StorySpot.Right => third * 2,
            _ => third
        };
        var (top, high) = (background.Height * (horizon - 0.12), background.Height * 0.16);
        var (paint, post) = (FindPaint(fence.Colour), third / 40);
        var apart = (third - post) / (Posts - 1);
        IEnumerable<XElement> rails = new[] { 0.2, 0.6 }.Select(at =>
            Bodies.MakeBox(left, top + high * at, third, high * 0.1, paint));
        IEnumerable<XElement> posts = Enumerable.Range(0, Posts).Select(at =>
            Bodies.MakeBox(left + apart * at, top, post, high, paint));
        return MakeGroup([.. rails, .. posts], isMaybe: false, isPale: false);
    }

    /// <summary>The figure of one of them in this box, paler for one who is gone and dashed for a maybe.</summary>
    public XElement DrawFigure(ISceneEntry entry, RectangleF box, bool isGone)
    {
        var paint = FindPaint(entry.Colour);
        var (left, top, wide, high) = ((double)box.Left, (double)box.Top, (double)box.Width, (double)box.Height);
        List<XElement> parts = entry switch
        {
            ScenePerson => Bodies.DrawPerson(left, top, wide, high, paint),
            SceneAnimal => Bodies.DrawAnimal(left, top, wide, high, paint),
            { Id.Kind: SceneIdKind.Vehicle } => DrawVehicle(left, top, wide, high, paint),
            _ => [Bodies.MakeBox(left, top, wide, high, paint)]
        };
        if (MakeTouch(entry, left, top, wide, high) is { } touch) parts.Add(touch);
        return MakeGroup(parts, entry.Certainty is SceneCertainty.Maybe, isGone);
    }

    /// <summary>A cabin with a window, a body under it and two wheels.</summary>
    private static List<XElement> DrawVehicle(double left, double top, double wide, double high, string paint)
    {
        var wheel = Math.Min(high * 0.18, wide * 0.12);
        return
        [
            Bodies.MakeBox(left + wide * 0.2, top, wide * 0.6, high * 0.45, paint),
            Bodies.MakeBox(left + wide * 0.27, top + high * 0.08, wide * 0.46, high * 0.28, Sky),
            Bodies.MakeBox(left, top + high * 0.4, wide, high * 0.6 - wheel, paint),
            .. new[] { 0.22, 0.78 }.Select(at => Canvas.Make("circle", ("cx", left + wide * at),
                ("cy", top + high - wheel), ("r", wheel), ("fill", PaintTable.Ink)))
        ];
    }

    /// <summary>What makes the plain boxes a body: a line between the legs, and an eye for an animal.</summary>
    private static XElement? MakeTouch(ISceneEntry entry, double left, double top, double wide, double high)
    {
        if (entry is ScenePerson)
            return Canvas.Make("line", ("x1", left + wide / 2), ("y1", top + high * 0.55), ("x2", left + wide / 2),
                ("y2", top + high));
        if (entry is not SceneAnimal) return null;

        var head = Math.Min(high, wide) * 0.2;
        return Canvas.Make("circle", ("cx", left + head * 0.7), ("cy", top + head * 0.8), ("r", head * 0.2),
            ("fill", "#ffffff"));
    }

    private XElement MakeGroup(IReadOnlyList<XElement> parts, bool isMaybe, bool isPale)
    {
        var line = background.Height * OutlineShare;
        foreach (var part in parts)
        {
            part.SetAttributeValue("rx", Canvas.Write(line * 3));
            if (isPale && part.Attribute("fill") is { } fill) fill.Value = Fade(fill.Value);
        }

        var ink = isPale ? Fade(PaintTable.Ink) : PaintTable.Ink;
        var group = Canvas.Make("g", ("stroke", ink), ("stroke-width", line));
        if (isMaybe) group.SetAttributeValue("stroke-dasharray", Canvas.Write(line * 4));
        group.Add(parts);
        return group;
    }

    /// <summary>The paint of a plate's letters, a little paler for whoever is gone, and still easy to read.</summary>
    public static string FindInk(bool isGone) => isGone ? Fade(PaintTable.Ink, PalerLetters) : PaintTable.Ink;

    /// <summary>The same paint, mixed with white. Unlike a clear one it shows nothing of what is behind.</summary>
    private static string Fade(string paint, double paler = Paler)
    {
        var channels = Convert.FromHexString(paint[1..]).Select(one => (byte)(one + (byte.MaxValue - one) * paler));
        return $"#{Convert.ToHexStringLower([.. channels])}";
    }

    private static string FindPaint(ClothingColour colour) =>
        PaintTable.FindPaint(colour) is var paint && paint == PaintTable.None ? NotKnown : paint;
}

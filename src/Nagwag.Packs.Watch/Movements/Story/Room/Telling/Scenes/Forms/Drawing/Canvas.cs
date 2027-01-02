using System.Globalization;
using System.Xml.Linq;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Drawing;

/// <summary>Makes the few elements a scene is drawn with, in the background's own units.</summary>
internal sealed class Canvas(SceneBackground background)
{
    private static readonly XNamespace Svg = BackgroundFile.Svg;

    /// <summary>How high the sheet below the drawing is, as a share of the drawing: the same for every scene.</summary>
    private const double SheetShare = 0.6;

    /// <summary>One line of letters, as a share of the drawing's height.</summary>
    private const double LineShare = 0.024;

    /// <summary>How high one line is.</summary>
    public double Line => LineShare * background.Height;

    /// <summary>The whole drawing around these parts, the background first where there is one.</summary>
    public XElement MakeWhole(IEnumerable<XElement> parts)
    {
        var size = $"0 0 {Write(background.Width)} {Write(background.Height * (1 + SheetShare))}";
        return new XElement(Svg + "svg", new XAttribute("viewBox", size),
            background.Shapes.Count == 0 ? null : MakeGroup("background", null, MakeShapes(background)), parts);
    }

    /// <summary>The shapes of a background as its file has them, the one furthest back first.</summary>
    public static IReadOnlyList<XElement> MakeShapes(SceneBackground background) =>
    [
        .. background.Shapes.Select(shape => new XElement(Svg + shape.Element,
            shape.Attributes.Select(one => new XAttribute(one.Key, one.Value))))
    ];

    /// <summary>Some elements together, with the words that belong to them; none for no words.</summary>
    public static XElement MakeGroup(string id, string? title, IReadOnlyList<XElement> parts) =>
        new(Svg + "g", new XAttribute("id", id), title is null ? null : new XElement(Svg + "title", title), parts);

    /// <summary>An element with these attributes.</summary>
    public static XElement Make(string name, params (string Name, object Value)[] attributes) =>
        new(Svg + name, attributes.Select(one =>
            new XAttribute(one.Name, one.Value is double number ? Write(number) : one.Value)));

    /// <summary>A line of letters.</summary>
    public XElement MakeText(double x, double y, string words)
    {
        var text = Make("text", ("x", x), ("y", y), ("font-size", Line), ("fill", PaintTable.Ink));
        text.Add(new XText(words));
        return text;
    }

    /// <summary>A number as short as a drawing needs it.</summary>
    public static string Write(double number) => number.ToString("0.##", CultureInfo.InvariantCulture);
}

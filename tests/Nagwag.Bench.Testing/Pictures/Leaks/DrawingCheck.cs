using System.Xml;
using System.Xml.Linq;

namespace Nagwag.Bench.Testing.Pictures.Leaks;

/// <summary>Reads the drawings in a text, which may show shapes and words and lead nowhere.</summary>
internal static class DrawingCheck
{
    private const string Start = "<svg", End = "</svg>";

    /// <summary>The one address a drawing has, which says that it is one.</summary>
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    private static readonly string[] Shapes = ["svg", "title", "g", "circle", "rect", "path", "text"];

    /// <summary>How something in a drawing leads out of it.</summary>
    private static readonly string[] WaysOut = ["://", "url(", "data:"];

    /// <summary>Whether every drawing in the text holds those shapes alone; so it is when there is none.</summary>
    public static bool HoldsShapesAlone(string text)
    {
        for (var at = Find(text, Start, 0); at >= 0; at = Find(text, Start, at + 1))
        {
            var end = Find(text, End, at);
            if (end < 0 || !IsShapesAlone(text[at..(end + End.Length)])) return false;
        }

        return true;
    }

    /// <summary>Whether one drawing holds them alone. One that can't be read doesn't.</summary>
    private static bool IsShapesAlone(string drawing)
    {
        try
        {
            return XElement.Parse(drawing).DescendantsAndSelf().All(IsAShape);
        }
        catch (XmlException)
        {
            return false;
        }
    }

    /// <summary>Whether this is one of the shapes, and nothing in it leads anywhere.</summary>
    private static bool IsAShape(XElement element) =>
        element.Name.Namespace == Svg && Shapes.Contains(element.Name.LocalName) &&
        element.Nodes().All(node => node is XElement || (node is XText words && !LeadsOut(words.Value))) &&
        element.Attributes().All(attribute => attribute.IsNamespaceDeclaration
            ? attribute.Value == Svg.NamespaceName
            : attribute.Name.LocalName is not ("href" or "src") && !LeadsOut(attribute.Value));

    /// <summary>Whether this names a place outside the drawing.</summary>
    private static bool LeadsOut(string value) =>
        WaysOut.Any(way => value.Contains(way, StringComparison.OrdinalIgnoreCase));

    /// <summary>Where this next stands in the text.</summary>
    private static int Find(string text, string sign, int from) =>
        text.IndexOf(sign, from, StringComparison.OrdinalIgnoreCase);
}

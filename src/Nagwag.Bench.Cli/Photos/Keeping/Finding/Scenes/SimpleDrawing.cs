using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Scenes;

/// <summary>
/// The simple drawing of a scene, made anew from the few parts it may have: figures, their ways and lines of words. The
/// place's own background, a picture and anything else are left out, so none of it can reach a model.
/// </summary>
internal static class SimpleDrawing
{
    /// <summary>The group the place itself is drawn in.</summary>
    private const string Background = "background";

    /// <summary>How the name of a group ends that shows where somebody went.</summary>
    private const string Way = "-way";

    /// <summary>The most letters of a way's line. An outline traced from a photo has more.</summary>
    private const int LongestWay = 2000;

    private const int LongestName = 60;

    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    private static readonly string[] Numbers =
        ["x", "y", "width", "height", "cx", "cy", "r", "font-size", "stroke-width", "stroke-dasharray"];

    /// <summary>It follows no address and takes no outside part.</summary>
    private static readonly XmlReaderSettings Closed = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null
    };

    /// <summary>The drawing with only those parts; none when it is no drawing at all.</summary>
    public static string? Clean(string svg)
    {
        try
        {
            using var reader = XmlReader.Create(new StringReader(svg), Closed);
            var drawing = XElement.Load(reader);
            if (drawing.Name != Svg + "svg") return null;

            var size = drawing.Attributes("viewBox").Where(one => one.Value.Split(' ').All(IsNumber));
            var parts = drawing.Elements()
                .Select(part => part.Name.LocalName is "g" ? KeepGroup(part) : KeepText(part));
            var address = new XAttribute("xmlns", Svg.NamespaceName);
            return new XElement(Svg + "svg", address, size, parts).ToString(SaveOptions.DisableFormatting);
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>A figure or a way with its shapes; none for the background, or for one without a plain name.</summary>
    private static XElement? KeepGroup(XElement group)
    {
        var name = group.Attribute("id")?.Value;
        if (name is null || !IsName(name) || name.StartsWith(Background, StringComparison.OrdinalIgnoreCase))
            return null;

        var isWay = name.EndsWith(Way, StringComparison.Ordinal);
        return new XElement(Svg + "g", new XAttribute("id", name), group.Elements().Select(part =>
            part.Name.LocalName switch
            {
                "title" or "text" => KeepText(part),
                "rect" or "circle" => KeepShape(part),
                "path" when isWay => KeepShape(part),
                _ => null
            }));
    }

    /// <summary>A line of words; none for another element, or for words no scene has.</summary>
    private static XElement? KeepText(XElement text) =>
        text.Name.LocalName is "title" or "text" && !text.HasElements && PlainScene.IsPlain(text.Value)
            ? new XElement(Svg + text.Name.LocalName, KeepAttributes(text), text.Value)
            : null;

    private static XElement KeepShape(XElement shape) =>
        new(Svg + shape.Name.LocalName, KeepAttributes(shape));

    private static IEnumerable<XAttribute> KeepAttributes(XElement part) => part.Attributes()
        .Where(one => one.Name.Namespace == XNamespace.None && IsAllowed(one.Name.LocalName, one.Value))
        .Select(one => new XAttribute(one.Name, one.Value));

    private static bool IsAllowed(string name, string value) => name switch
    {
        "id" => IsName(value),
        "fill" or "stroke" => IsPaint(value),
        "d" => value.Length <= LongestWay &&
               value.All(letter => char.IsAsciiDigit(letter) || " .,-ML".Contains(letter)),
        _ => Numbers.Contains(name) && IsNumber(value)
    };

    private static bool IsName(string text) => text.Length is > 0 and <= LongestName &&
        text.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is '-' or '_' or ' ');

    /// <summary>None, #rgb or #rrggbb. Anything else could name something outside the drawing.</summary>
    private static bool IsPaint(string text) => text == "none" ||
        (text is ['#', .. var digits] && digits.Length is 3 or 6 && digits.All(char.IsAsciiHexDigit));

    private static bool IsNumber(string text) =>
        text.Length <= 12 && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
}

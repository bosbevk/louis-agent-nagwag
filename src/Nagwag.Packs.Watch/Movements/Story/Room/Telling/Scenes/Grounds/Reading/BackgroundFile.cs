using System.Xml;
using System.Xml.Linq;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;

/// <summary>
/// Reads the drawing of a place from its file, and refuses whatever a plain drawing doesn't need. What it gives is
/// written anew from the checked parts, so nothing else of the file goes on to a model.
/// </summary>
/// <seealso href="https://owasp.org/www-community/vulnerabilities/XML_External_Entity_(XXE)_Processing">OWASP: XML External Entity processing</seealso>
internal static class BackgroundFile
{
    /// <summary>The name SVG goes by.</summary>
    public const string Svg = "http://www.w3.org/2000/svg";

    /// <summary>The most bytes of a file.</summary>
    private const int MostBytes = 16 * 1024;

    /// <summary>The most shapes. About twenty do for a street.</summary>
    private const int MostShapes = 60;

    /// <summary>The background in this file, or why it isn't used.</summary>
    public static BackgroundRead Read(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            if (file.Length > MostBytes) return Refuse(BackgroundFault.TooLarge);

            using var text = new StreamReader(file);
            return Parse(text.ReadToEnd());
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return Refuse(BackgroundFault.CantBeRead);
        }
    }

    /// <summary>The same, from the file's text.</summary>
    public static BackgroundRead Parse(string text)
    {
        if (text.Length > MostBytes) return Refuse(BackgroundFault.TooLarge);

        // Without a document type and a resolver, reading it can fetch nothing and grow nothing.
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true
        };
        try
        {
            using var reader = XmlReader.Create(new StringReader(text), settings);
            return ReadDrawing(XElement.Load(reader));
        }
        catch (XmlException)
        {
            return Refuse(BackgroundFault.Refused);
        }
    }

    private static BackgroundRead ReadDrawing(XElement root)
    {
        XNamespace svg = Svg;
        if (root.Name != svg + "svg" || root.Attributes().Any(one => !IsOfRoot(one)) || FindSize(root) is not { } size)
            return Refuse(BackgroundFault.Refused);
        if (root.DescendantNodes().OfType<XText>().Any(text => !string.IsNullOrWhiteSpace(text.Value)) ||
            root.Elements().Any(element => element.Name.Namespace != svg))
            return Refuse(BackgroundFault.Refused);
        if (root.Elements().Count() is 0 or > MostShapes)
            return Refuse(root.HasElements ? BackgroundFault.TooLarge : BackgroundFault.Refused);

        var read = root.Elements().Select(BackgroundShapes.Read).ToList();
        if (read.Find(one => one.Shape is null) is { Fault: not BackgroundFault.None } refused)
            return Refuse(refused.Fault);

        List<SceneShape> shapes = [.. read.Select(one => one.Shape).OfType<SceneShape>()];
        if (shapes.DistinctBy(shape => shape.Name).Count() < shapes.Count) return Refuse(BackgroundFault.Refused);

        return new BackgroundRead(new SceneBackground(size.X, size.Y, FindLevel(root, "data-far-above"),
            FindLevel(root, "data-close-below"), shapes), BackgroundFault.None);
    }

    /// <summary>Whether the drawing's own element may have it.</summary>
    private static bool IsOfRoot(XAttribute one) => one.IsNamespaceDeclaration
        ? one.Name.LocalName == "xmlns" && one.Value == Svg
        : one.Name.ToString() is "viewBox" or "width" or "height" or "data-far-above" or "data-close-below";

    /// <summary>How wide and high it is; none when it doesn't start at 0 0.</summary>
    private static DrawnPoint? FindSize(XElement root) =>
        (root.Attribute("viewBox")?.Value ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries) is
            ["0", "0", var wide, var high] && PathPoints.TryReadNumber(wide, out var width) && width > 0 &&
        PathPoints.TryReadNumber(high, out var height) && height > 0
            ? new DrawnPoint(width, height)
            : null;

    private static double? FindLevel(XElement root, string name) =>
        PathPoints.TryReadNumber(root.Attribute(name)?.Value ?? "", out var level) ? level : null;

    private static BackgroundRead Refuse(BackgroundFault fault) => new(null, fault);
}

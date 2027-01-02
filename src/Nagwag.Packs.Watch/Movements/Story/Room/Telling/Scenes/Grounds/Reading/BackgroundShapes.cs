using System.Xml.Linq;
using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;

/// <summary>Checks one shape of a background file. Only what is on its short lists gets through.</summary>
internal static class BackgroundShapes
{
    /// <summary>The most corners of one shape: a plain one has few, and a traced outline has many.</summary>
    private const int MostCorners = 40;

    /// <summary>The longest name.</summary>
    private const int LongestName = 40;

    /// <summary>Into how many corners a circle is cut.</summary>
    private const int CircleCorners = 16;

    private static readonly string[] Paints = ["fill", "stroke"];
    private static readonly string[] Numbers = ["x", "y", "width", "height", "cx", "cy", "r", "stroke-width"];

    /// <summary>The shape, or why it is refused.</summary>
    public static (SceneShape? Shape, BackgroundFault Fault) Read(XElement element)
    {
        if (element.HasElements || element.Name.LocalName is not ("path" or "rect" or "circle"))
            return (null, BackgroundFault.Refused);

        var said = element.Attributes().ToDictionary(one => one.Name.ToString(), one => one.Value);
        if (!said.Remove("id", out var id) || !IsName(id)) return (null, BackgroundFault.Refused);

        var use = said.Remove("class", out var given) ? given : ShapeRole.Scenery.Wire();
        var roles = Enum.GetValues<ShapeRole>().Where(one => one.Wire() == use).ToList();
        if (roles.Count == 0 || !said.All(one => IsPlain(element.Name.LocalName, one.Key, one.Value)))
            return (null, BackgroundFault.Refused);

        return ReadCorners(element.Name.LocalName, said) switch
        {
            null or { Count: < 2 } => (null, BackgroundFault.Refused),
            { Count: > MostCorners } => (null, BackgroundFault.TooLarge),
            var corners => (new SceneShape(id.Replace('-', ' '), roles[0], corners, element.Name.LocalName,
                [KeyValuePair.Create("id", id), .. said]), BackgroundFault.None)
        };
    }

    /// <summary>Small letters, digits and dashes, so no name is an id of the scene or a sentence.</summary>
    private static bool IsName(string id) => id.Length is > 0 and <= LongestName && char.IsAsciiLetterLower(id[0]) &&
        id.All(letter => char.IsAsciiLetterLower(letter) || char.IsAsciiDigit(letter) || letter == '-');

    private static bool IsPlain(string element, string name, string value) => name switch
    {
        // Only a path's is read as corners, so on anything else it would be free text.
        "d" => element == "path",
        _ when Paints.Contains(name) => IsPaint(value),
        _ => Numbers.Contains(name) && PathPoints.TryReadNumber(value, out _)
    };

    /// <summary>"none", #rgb or #rrggbb: anything else could name something outside the drawing.</summary>
    private static bool IsPaint(string value) => value == "none" ||
        (value is ['#', .. var digits] && digits.Length is 3 or 6 && digits.All(char.IsAsciiHexDigit));

    private static IReadOnlyList<DrawnPoint>? ReadCorners(string element, Dictionary<string, string> said)
    {
        if (element == "path") return said.TryGetValue("d", out var path) ? PathPoints.Read(path) : null;

        double Number(string name) =>
            said.TryGetValue(name, out var text) && PathPoints.TryReadNumber(text, out var number) ? number : 0;

        if (element == "circle")
            return
            [
                .. Enumerable.Range(0, CircleCorners).Select(corner => Math.Tau * corner / CircleCorners)
                    .Select(turn => new DrawnPoint(Number("cx") + Number("r") * Math.Cos(turn),
                        Number("cy") + Number("r") * Math.Sin(turn)))
            ];

        var (left, top) = (Number("x"), Number("y"));
        var (right, bottom) = (left + Number("width"), top + Number("height"));
        return
        [
            new DrawnPoint(left, top), new DrawnPoint(right, top), new DrawnPoint(right, bottom),
            new DrawnPoint(left, bottom)
        ];
    }
}

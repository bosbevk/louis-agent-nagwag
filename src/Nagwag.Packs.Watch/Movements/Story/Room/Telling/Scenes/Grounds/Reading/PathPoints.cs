using System.Globalization;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Reading;

/// <summary>
/// Reads the corners out of a path's own text, for one closed or open line of straight pieces: M, L, H, V and a last Z.
/// </summary>
/// <seealso href="https://www.w3.org/TR/SVG2/paths.html#PathData">SVG 2: path data</seealso>
internal static class PathPoints
{
    /// <summary>The corners; none when the path has anything else, such as a curve.</summary>
    public static IReadOnlyList<DrawnPoint>? Read(string path)
    {
        if (Split(path) is not ["M", _, _, ..] pieces) return null;

        var points = new List<DrawnPoint>();
        var (command, at) = ("", 0);
        while (at < pieces.Count)
        {
            // Numbers without a letter of their own go on with the last one.
            if (char.IsLetter(pieces[at][0])) command = pieces[at++];
            var (x, y) = (ReadAt(pieces, at), ReadAt(pieces, at + 1));
            var last = points.LastOrDefault();
            (DrawnPoint? Next, int Used) step = command switch
            {
                "M" when points.Count > 0 && char.IsLetter(pieces[at - 1][0]) => (null, 0),
                "M" or "L" when x is { } toX && y is { } toY => (new DrawnPoint(toX, toY), 2),
                "H" when x is { } across => (last with { X = across }, 1),
                "V" when x is { } down => (last with { Y = down }, 1),
                _ => (null, 0)
            };
            if (step.Next is not { } point) return command == "Z" && at == pieces.Count ? points : null;

            points.Add(point);
            at += step.Used;
        }

        return points;
    }

    private static double? ReadAt(IReadOnlyList<string> pieces, int at) =>
        at < pieces.Count && TryReadNumber(pieces[at], out var number) ? number : null;

    /// <summary>A plain number of a drawing, such as 12 or -3.5, and never "NaN" or "1e9".</summary>
    public static bool TryReadNumber(string text, out double number) =>
        double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out number) && double.IsFinite(number) && Math.Abs(number) <= 10_000;

    /// <summary>Each letter and each number by itself.</summary>
    private static List<string> Split(string path)
    {
        var pieces = new List<string>();
        var number = "";
        foreach (var letter in path)
        {
            var isInNumber = char.IsAsciiDigit(letter) || letter == '.';
            if (!isInNumber)
            {
                if (number.Length > 0) pieces.Add(number);
                number = "";
            }

            if (isInNumber || letter == '-') number += letter;
            else if (letter != ',' && !char.IsWhiteSpace(letter)) pieces.Add(letter.ToString());
        }

        if (number.Length > 0) pieces.Add(number);
        return pieces;
    }
}

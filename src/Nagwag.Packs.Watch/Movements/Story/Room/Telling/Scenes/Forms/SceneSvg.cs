using System.Xml.Linq;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Drawing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

/// <summary>
/// A scene as a drawing with all its words: the background, which no model gets, then the figures and their ways, and
/// below them the rest in words. It has shapes and letters alone, so no picture, link or script.
/// </summary>
internal static class SceneSvg
{
    /// <summary>
    /// The drawing a model may read. It never has the background, since that may be traced from a photo.
    /// </summary>
    public static string WriteForModel(SceneSheet sheet) =>
        Write(sheet with { Background = sheet.Background with { Shapes = [] } });

    /// <summary>The same on the background, for tests on places that aren't anybody's. It is kept nowhere.</summary>
    public static string Write(SceneSheet sheet)
    {
        var (canvas, figures) = (new Canvas(sheet.Background), new Figures(sheet.Background));
        List<SheetEntry> entries = [.. sheet.Things, .. sheet.Animals, .. sheet.People];

        // Whoever stands lower is nearer, so they are drawn over the others.
        var drawn = entries.Where(one => Figures.IsDrawn(one.Entry))
            .OrderBy(one => one.Entry.Place.Area is { } area ? area.Top + area.Height : 0).Select(figures.Draw);

        // The ways lie under everybody, so no line runs over a figure.
        var ways = sheet.Moved.Select(move => DrawWay(move, sheet));
        var listed = entries.Where(one => !Figures.IsDrawn(one.Entry)).Select(one => one.Tell());
        var words = TellBelow(sheet, listed).Select((line, at) =>
            canvas.MakeText(canvas.Line, sheet.Background.Height + canvas.Line * (at + 1) * 1.2, line));

        return canvas.MakeWhole([.. ways, .. drawn, .. words]).ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>
    /// Somebody's way: a line with a point for each time, named for it. It is broken where the way isn't known.
    /// </summary>
    private static XElement DrawWay(SheetMove move, SceneSheet sheet)
    {
        var points = move.Points.Select(point => (point.Time, point.IsAfterBreak,
            X: point.X * sheet.Background.Width / 100, Y: point.Y * sheet.Background.Height / 100)).ToList();
        var line = string.Concat(points.Select((point, at) =>
            $"{(at == 0 || point.IsAfterBreak ? "M" : " ")}{Canvas.Write(point.X)} {Canvas.Write(point.Y)}"));
        var path = Canvas.Make("path", ("fill", PaintTable.None), ("stroke", PaintTable.Ink), ("stroke-width", 0.4),
            ("d", line));
        var dots = points.Select(point => Canvas.Make("circle",
            ("id", $"{move.Id}-{string.Concat(point.Time.Where(char.IsAsciiLetterOrDigit))}"),
            ("cx", point.X), ("cy", point.Y), ("r", 0.7), ("fill", PaintTable.Ink)));
        return Canvas.MakeGroup($"{move.Id}-way", string.Join(' ', move.Lines), [path, .. dots]);
    }

    private static IEnumerable<string> TellBelow(SceneSheet sheet, IEnumerable<string> listed)
    {
        if (sheet.Place.Length > 0) yield return sheet.Place;
        yield return sheet.Head;

        foreach (var line in listed) yield return line;
        if (sheet.AlsoThere.Length > 0) yield return SceneWords.Fill(SceneMessage.AlsoThere, sheet.AlsoThere);

        yield return MessageText.Format(SceneMessage.Happened);
        foreach (var one in sheet.Happened.Select(one => one.Tell()).DefaultIfEmpty(sheet.WhenEmpty.Happened))
            yield return one;
        if (sheet.NotTold.Length > 0) yield return SceneWords.Fill(SceneMessage.NotTold, sheet.NotTold);
        yield return SceneWords.Fill(SceneMessage.New, sheet.News);
        yield return SceneWords.Fill(SceneMessage.Unknown, sheet.NotKnown);
    }
}

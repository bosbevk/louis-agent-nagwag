using System.Xml.Linq;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Drawing;

/// <summary>
/// Draws one of a scene as a plain figure where their box is: one figure for people, one for animals and a box for a
/// thing. Clothes, animals and things get a colour, and only one that was named.
/// </summary>
internal sealed class Figures(SceneBackground background)
{
    /// <summary>The figure's outline, and the dashes that say "maybe".</summary>
    private const double Outline = 0.3;

    /// <summary>The longest name of a thing that is written beside its id.</summary>
    private const int LongestName = 20;

    /// <summary>How wide a letter is at most, as a share of the line's height.</summary>
    private const double LetterShare = 0.6;

    private readonly Canvas _canvas = new(background);

    /// <summary>
    /// Whether they are drawn: whoever isn't in the newest photo is only listed, and so is one without any place.
    /// </summary>
    public static bool IsDrawn(ISceneEntry entry) => entry.Seen.Presence is ScenePresence.Here &&
        (entry.Place.Area is not null || entry.Place.Spot is not StorySpot.CannotTell);

    /// <summary>The figure with its id above it, and all its fields as its words.</summary>
    public XElement Draw(SheetEntry one)
    {
        var entry = one.Entry;
        var area = entry.Place.Area ?? GuessArea(entry.Place.Spot);
        var (left, top) = (area.Left * background.Width, area.Top * background.Height);
        var (wide, high) = (area.Width * background.Width, area.Height * background.Height);
        var paint = PaintTable.FindPaint(entry.Colour);
        List<XElement> parts = entry switch
        {
            ScenePerson => DrawPerson(left, top, wide, high, paint),
            SceneAnimal => DrawAnimal(left, top, wide, high, paint),
            _ => [MakeBox(left, top, wide, high, paint)]
        };
        foreach (var part in parts)
        {
            part.SetAttributeValue("stroke", PaintTable.Ink);
            part.SetAttributeValue("stroke-width", Canvas.Write(Outline));
            if (entry.Certainty is SceneCertainty.Maybe) part.SetAttributeValue("stroke-dasharray", "1");
        }

        return Canvas.MakeGroup(entry.Id.Tell(), one.Tell(),
            [.. parts, _canvas.MakeText(left, Math.Max(_canvas.Line, top - _canvas.Line / 2), TellLabel(entry, left))]);
    }

    /// <summary>The id, a thing's short name where there is room, and whether the place is a guess.</summary>
    private string TellLabel(ISceneEntry entry, double left)
    {
        var label = entry.Id.Tell();
        if (entry is SceneThing thing && SceneWords.Take(thing.Name, LongestName + 1) is { Length: > 0 } name)
        {
            var isSure = thing.Certainty is SceneCertainty.Sure && thing.NamedBy is not SceneSource.RfDetr;
            var said = isSure ? name : MessageText.Format(SceneMessage.Seems, new SceneWordsHoles(name));
            var named = $"{label} {said}";
            var fits = left + named.Length * LetterShare * _canvas.Line <= background.Width;
            if (name.Length <= LongestName && fits) label = named;
        }

        return entry.Place.Area is null ? $"{label}, {MessageText.Format(SceneMessage.PlaceIsGuess)}" : label;
    }

    /// <summary>A head, legs and the clothes over them.</summary>
    private static List<XElement> DrawPerson(double left, double top, double wide, double high, string clothes)
    {
        var (middle, head) = (left + wide / 2, Math.Min(high * 0.08, wide / 2));
        return
        [
            Canvas.Make("circle", ("cx", middle), ("cy", top + head), ("r", head), ("fill", PaintTable.Neutral)),
            MakeBox(left + wide * 0.25, top + high * 0.5, wide * 0.5, high * 0.5, PaintTable.Neutral),
            MakeBox(left, top + head * 2, wide, high * 0.55 - head * 2, clothes)
        ];
    }

    /// <summary>
    /// Legs, a body over them and a head to the left. It is the same for every animal, whichever way it faces.
    /// </summary>
    private static List<XElement> DrawAnimal(double left, double top, double wide, double high, string paint)
    {
        var (head, leg) = (Math.Min(high * 0.2, wide * 0.2), wide * 0.12);
        var (body, belly) = (left + head, top + high * 0.7);
        return
        [
            MakeBox(body + leg, belly, leg, high * 0.3, paint),
            MakeBox(left + wide - leg * 2, belly, leg, high * 0.3, paint),
            MakeBox(body, top + head, wide - head, high * 0.7 - head, paint),
            Canvas.Make("circle", ("cx", left + head), ("cy", top + head), ("r", head), ("fill", paint))
        ];
    }

    private static XElement MakeBox(double left, double top, double wide, double high, string paint) =>
        Canvas.Make("rect", ("x", left), ("y", top), ("width", wide), ("height", high), ("fill", paint));

    /// <summary>The middle of the third somebody named, when there is no box.</summary>
    private static ViewArea GuessArea(StorySpot spot)
    {
        var left = spot switch
        {
            StorySpot.Left => 0.14,
            StorySpot.Right => 0.8,
            _ => 0.47
        };
        return new ViewArea(left, 0.45, 0.06, 0.2);
    }
}

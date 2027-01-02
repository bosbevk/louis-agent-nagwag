using System.Drawing;
using System.Xml.Linq;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Drawing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

/// <summary>
/// One picture of an event for the person: the place, everybody who was there with a short plate, and a title. It has
/// no id, no list and no word of a model.
/// </summary>
/// <param name="background">The drawing of the place, or a blank one.</param>
/// <param name="words">Its words, with the person's own times.</param>
internal sealed class PicturePage(SceneBackground background, PictureWords words)
{
    /// <summary>The title's band above the picture, and the heights of the letters, as shares of its height.</summary>
    private const double BandShare = 0.1;

    private const double TitleShare = 0.055;
    private const double NameShare = 0.038;
    private const double TimesShare = 0.03;

    /// <summary>How wide a letter is at most, as a share of its line's height.</summary>
    private const double LetterShare = 0.56;

    /// <summary>Where a plain ground begins when nobody stands further back.</summary>
    private const double Horizon = 0.5;

    private const double HighestHorizon = 0.2;

    /// <summary>How far above somebody's feet the ground still goes on.</summary>
    private const double BehindFeet = 0.05;

    private const string Letters = "Segoe UI, Arial, sans-serif";
    private const string Paper = "#ffffff";

    private readonly PictureShapes _shapes = new(background);

    /// <summary>The picture.</summary>
    /// <param name="scene">The scene after the newest look.</param>
    /// <param name="boxes">Where the person finder last had each of them.</param>
    /// <param name="title">What stands over it.</param>
    public string Write(Scene scene, FoundBoxes boxes, string title)
    {
        var figures = ListFigures(scene, boxes);
        var horizon = Math.Max(HighestHorizon,
            figures.Select(one => one.Box.Bottom / background.Height - BehindFeet).Append(Horizon).Min());
        // A drawing of the place has its own fences, and a guessed one would stand beside them.
        var fences = scene.Things.Where(one => background.Shapes.Count == 0 && PictureWords.IsFence(one))
            .DistinctBy(one => one.Place.Spot).Select(one => _shapes.DrawFence(one, horizon));

        var picture = new RectangleF(0, 0, (float)background.Width, (float)background.Height);
        var spots = new PlateSpots(picture, [.. figures.Select(one => one.Box)]);
        var plates = figures.Select(one => DrawPlate(one.Entry, one.Box, spots)).ToList();
        var band = background.Height * BandShare;
        string[] size = [.. new[] { 0, -band, background.Width, background.Height + band }.Select(Canvas.Write)];
        var page = Canvas.Make("svg", ("viewBox", string.Join(' ', size)), ("font-family", Letters));
        page.Add(Bodies.MakeBox(0, -band, background.Width, band, Paper),
            MakeLine(background.Width / 2, -band * 0.3, TitleShare, title, PaintTable.Ink),
            _shapes.DrawPlace(horizon), fences,
            figures.Select(one => _shapes.DrawFigure(one.Entry, one.Box, IsGone(one.Entry))),
            // Every pointer lies under the plates, so none runs over a name.
            plates.Select(one => one.Pointer), plates.Select(one => one.Plate));
        return page.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>
    /// Everybody and everything with a place and a name, in their boxes, in the order they are drawn: whoever is gone
    /// first, and then whoever stands lower last, since they are nearer.
    /// </summary>
    private List<(ISceneEntry Entry, RectangleF Box)> ListFigures(Scene scene, FoundBoxes boxes)
    {
        var things = scene.Things.Where(one => !PictureWords.IsFence(one) && PictureWords.NameOf(one).Length > 0 &&
            (background.Shapes.Count == 0 || !PictureWords.IsFixed(one)));
        return
        [
            .. boxes.Place(things.Concat<ISceneEntry>(scene.Animals).Concat(scene.People))
                .Select(one => (one.Entry, Scale(one.Area)))
                .OrderBy(one => !IsGone(one.Entry)).ThenBy(one => one.Item2.Bottom)
        ];
    }

    /// <summary>
    /// A small white plate with the name and, under it, from when until when they were seen, and the line that leads to
    /// it where it needs one.
    /// </summary>
    private (XElement? Pointer, XElement Plate) DrawPlate(ISceneEntry entry, RectangleF figure, PlateSpots spots)
    {
        var (name, times) = (PictureWords.NameOf(entry), words.TellTimes(entry.Seen.Since, entry.Seen.LastSeen));
        if (entry is SceneThing thing && PictureWords.IsFixed(thing)) times = "";

        var high = background.Height * NameShare;
        var letters = Math.Max(name.Length * NameShare, times.Length * TimesShare) * LetterShare;
        var wide = letters * background.Height + high;
        var tall = high * (times.Length > 0 ? 2.2 : 1.3);
        var box = spots.Place(figure, new SizeF((float)wide, (float)tall));

        var ink = PictureShapes.FindInk(IsGone(entry));
        var plate = Canvas.Make("g");
        var paper = Bodies.MakeBox(box.Left, box.Top, box.Width, box.Height, Paper);
        paper.SetAttributeValue("rx", Canvas.Write(high / 3));
        var middle = box.Left + box.Width / 2;
        plate.Add(paper, MakeLine(middle, box.Top + high, NameShare, name, ink),
            times.Length > 0 ? MakeLine(middle, box.Top + high * 1.9, TimesShare, times, ink) : null);
        return (MakePointer(box, figure, ink), plate);
    }

    /// <summary>A thin line from a plate that had to go further off to whom it is of; none for a near one.</summary>
    private XElement? MakePointer(RectangleF plate, RectangleF figure, string ink)
    {
        if (RectangleF.Inflate(plate, plate.Height / 4, plate.Height / 4).IntersectsWith(figure)) return null;

        return Canvas.Make("line", ("x1", plate.Left + plate.Width / 2.0), ("y1", plate.Top + plate.Height / 2.0),
            ("x2", figure.Left + figure.Width / 2.0), ("y2", (double)figure.Top), ("stroke", ink),
            ("stroke-width", background.Height * 0.003));
    }

    /// <summary>One line of words round this middle, as high as this share of the picture.</summary>
    private XElement MakeLine(double middle, double foot, double share, string line, string ink)
    {
        var text = Canvas.Make("text", ("x", middle), ("y", foot), ("text-anchor", "middle"),
            ("font-size", share * background.Height), ("fill", ink));
        text.Add(new XText(line));
        return text;
    }

    private RectangleF Scale(ViewArea area) => new((float)(area.Left * background.Width),
        (float)(area.Top * background.Height), (float)(area.Width * background.Width),
        (float)(area.Height * background.Height));

    private static bool IsGone(ISceneEntry entry) => entry.Seen.Presence is not ScenePresence.Here &&
        !(entry is SceneThing thing && PictureWords.IsFixed(thing));
}

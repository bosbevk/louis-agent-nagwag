using System.Xml.Linq;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Drawing;

/// <summary>The plain shapes that a person, an animal and a thing are made of, in the drawing's own units.</summary>
internal static class Bodies
{
    /// <summary>A head, legs and the clothes over them.</summary>
    public static List<XElement> DrawPerson(double left, double top, double wide, double high, string clothes)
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
    public static List<XElement> DrawAnimal(double left, double top, double wide, double high, string paint)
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

    /// <summary>A box in this paint.</summary>
    public static XElement MakeBox(double left, double top, double wide, double high, string paint) =>
        Canvas.Make("rect", ("x", left), ("y", top), ("width", wide), ("height", high), ("fill", paint));
}

using Nagwag.Packs.Watch.Reading.People.Looks;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Drawing;

/// <summary>
/// Which paint stands for a colour somebody named. It is a fixed table, so no colour in a drawing comes from a photo.
/// </summary>
internal static class PaintTable
{
    /// <summary>No paint, for what wasn't seen.</summary>
    public const string None = "none";

    /// <summary>The one paint of every head and body, which says nothing of anybody.</summary>
    public const string Neutral = "#9aa0a6";

    /// <summary>The paint of outlines, ways and letters.</summary>
    public const string Ink = "#26365f";

    /// <summary>The paint for this colour, and none for one that wasn't seen or has no one paint.</summary>
    public static string FindPaint(ClothingColour colour) => colour switch
    {
        ClothingColour.Black => "#1c1c1c",
        ClothingColour.White => "#ffffff",
        ClothingColour.Grey => "#808080",
        ClothingColour.Brown => "#7a4b2a",
        ClothingColour.Red => "#c62828",
        ClothingColour.Orange => "#ef6c00",
        ClothingColour.Yellow => "#fbc02d",
        ClothingColour.Green => "#2e7d32",
        ClothingColour.Blue => "#1e56b0",
        ClothingColour.Purple => "#6a1b9a",
        ClothingColour.Pink => "#ec6aa0",
        _ => None
    };
}

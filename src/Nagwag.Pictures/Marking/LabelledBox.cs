using Nagwag.Pictures.Cutting;

namespace Nagwag.Pictures.Marking;

/// <summary>A box to draw on a photo, in its pixels, and the words beside it.</summary>
/// <param name="Box">The box, wholly above the photo's strip.</param>
/// <param name="Label">The caller's words for it. Blank ones get no plate.</param>
public sealed record LabelledBox(PictureBox Box, string Label)
{
    /// <summary>More words, on a line under the label where there is room for it; blank for none.</summary>
    public string Words { get; init; } = "";

    /// <summary>What stands there instead where those have no room; blank for none.</summary>
    public string FewerWords { get; init; } = "";

    /// <summary>Whether somebody is in the box, so that no plate is put over their head.</summary>
    public bool IsPerson { get; init; }
}

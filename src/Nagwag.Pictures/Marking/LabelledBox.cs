using Nagwag.Pictures.Cutting;

namespace Nagwag.Pictures.Marking;

/// <summary>A box to draw on a photo, in its pixels, and the words beside it.</summary>
/// <param name="Box">The box, wholly above the photo's strip.</param>
/// <param name="Label">The caller's words for it. Blank ones get no plate.</param>
public sealed record LabelledBox(PictureBox Box, string Label);

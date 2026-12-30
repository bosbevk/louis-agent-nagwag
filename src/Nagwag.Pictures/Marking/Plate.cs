using SkiaSharp;

namespace Nagwag.Pictures.Marking;

/// <summary>A plate with words on a photo.</summary>
/// <param name="Spot">Where it is.</param>
/// <param name="Lines">What stands on it, line by line.</param>
internal sealed record Plate(SKRectI Spot, IReadOnlyList<string> Lines);

namespace Nagwag.Pictures.Cutting;

/// <summary>The box, its longest side at most and an optional place to measure the light in the photo.</summary>
public sealed record CutOrder(PictureBox Box, int LongestSide, PictureBox? Light = null)
{
    /// <summary>Whether a smaller place is drawn up to the longest side. Else it keeps its own size.</summary>
    public bool Enlarges { get; init; }
}

using Nagwag.Pictures.Opening;

namespace Nagwag.Pictures.Cutting;

/// <summary>Pixels from the left and top up to, but excluding, the right and bottom edges.</summary>
public sealed record PictureBox(int Left, int Top, int Right, int Bottom)
{
    /// <summary>Whether this box has pixels and lies wholly in the picture.</summary>
    public bool Fits(PictureSize size) =>
        Left >= 0 && Top >= 0 && Right <= size.Width && Bottom <= size.Height &&
        Right > Left && Bottom > Top;

    /// <summary>Whether the whole box to measure lies in this cut.</summary>
    internal bool Contains(PictureBox light) =>
        light.Left >= Left && light.Top >= Top && light.Right <= Right && light.Bottom <= Bottom &&
        light.Right > light.Left && light.Bottom > light.Top;
}

namespace Nagwag.Pictures.Opening;

/// <summary>A picture's width and height in pixels.</summary>
public sealed record PictureSize(int Width, int Height)
{
    /// <summary>
    /// The size a JPEG says it has, read before any of its pixels; none when it doesn't say it in a way we can read.
    /// </summary>
    public static PictureSize? TryRead(ReadOnlySpan<byte> jpeg) =>
        OpenedPicture.FindSize(jpeg) is { Width: > 0, Height: > 0 } size ? size : null;
}

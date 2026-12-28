using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>What a JPEG says of itself before its pixels start.</summary>
internal static class JpegHead
{
    /// <summary>How many rows this JPEG says it has, or none when it doesn't say it in a way we can read.</summary>
    public static int? FindHeight(ReadOnlySpan<byte> jpeg) => PictureSize.TryRead(jpeg)?.Height;
}

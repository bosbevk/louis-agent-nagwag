namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// How many bytes one reply of the Eye's may hold, and how long a photo may take in all, from the first word to the Eye
/// to the whole picture.
/// </summary>
public sealed record PhotoLimits(int ReplyBytes, TimeSpan Time)
{
    /// <summary>
    /// The limits a program runs with. A camera's settings allow a picture of 8 MiB, and it travels as text, which
    /// makes it a third larger.
    /// </summary>
    public static PhotoLimits Default { get; } = new(ReplyBytes: 16 * 1024 * 1024, Time: TimeSpan.FromSeconds(30));
}

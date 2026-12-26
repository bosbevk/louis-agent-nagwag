namespace Nagwag.Packs.Watch.Photos;

/// <summary>
/// How many bytes one reply of the Eye's may hold, how long a photo may take in all, from the first word to the Eye to
/// the whole picture, and how many letters of the Eye's own words are kept.
/// </summary>
public sealed record PhotoLimits(int ReplyBytes, TimeSpan Time, int SaidLetters)
{
    /// <summary>
    /// The limits a program runs with. A camera's settings allow a picture of 8 MiB, and it travels as text, which
    /// makes it a third larger; the Eye's sentence about one has about seventy letters.
    /// </summary>
    public static PhotoLimits Default { get; } =
        new(ReplyBytes: 16 * 1024 * 1024, Time: TimeSpan.FromSeconds(30), SaidLetters: 500);
}

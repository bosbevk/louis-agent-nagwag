using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Photos;

/// <summary>The times and sizes that taking a photo is held to.</summary>
/// <param name="ReplyBytes">How many bytes one reply of the Eye's may hold.</param>
/// <param name="Time">
/// How long one try of a person's may take once it has the camera's turn, from the first word to the Eye to the whole
/// picture.
/// </param>
/// <param name="SaidLetters">How many letters of the Eye's own words are kept.</param>
/// <param name="TurnWait">
/// How long a person waits for the camera's turn. A photo nobody asked for holds it 19 seconds at most, 8 until it asks
/// and 11 for the answer, so theirs always comes after it.
/// </param>
/// <param name="UntilAnswered">
/// How long the Eye has to answer one ask, whoever's it is: the 10 seconds after which it calls its own camera broken
/// by default, and one more.
/// </param>
public sealed record PhotoLimits(int ReplyBytes, TimeSpan Time, int SaidLetters, TimeSpan TurnWait,
    TimeSpan UntilAnswered)
{
    /// <summary>
    /// The limits a program runs with. A camera's settings allow a picture of 8 MiB, and it travels as text, which
    /// makes it a third larger; the Eye's sentence about one has about seventy letters.
    /// </summary>
    public static PhotoLimits Default { get; } = new(
        ReplyBytes: 16 * 1024 * 1024,
        Time: TimeSpan.FromSeconds(30),
        SaidLetters: 500,
        TurnWait: TimeSpan.FromSeconds(20),
        UntilAnswered: TimeSpan.FromSeconds(11));

    /// <summary>How short or long a person may make one try. The shortest leaves 4 seconds for the fetch.</summary>
    public static AllowedRange<TimeSpan> TimeRange { get; } = new(TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(60));

    /// <summary>How short or long a person may make the wait for the camera's turn.</summary>
    public static AllowedRange<TimeSpan> TurnWaitRange { get; } =
        new(TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(60));

    /// <summary>The bounds of the biggest reply, with room for a picture sent as text.</summary>
    public static AllowedRange<int> ReplyBytesRange { get; } = new(12 * 1024 * 1024, 32 * 1024 * 1024);

    /// <summary>The bounds of how many letters of the Eye's words are kept.</summary>
    public static AllowedRange<int> SaidLettersRange { get; } = new(100, 2000);
}

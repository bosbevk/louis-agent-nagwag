namespace Nagwag.Packs.Watch.Reading;

/// <summary>
/// How long the model may take over one picture and over several, how big a picture and all of them together may be,
/// and how much it may answer: the tokens, the room it is told of, and the room an answer is held to.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record ReadingLimits(TimeSpan OnePicture, TimeSpan SeveralPictures, int PictureBytes, int TogetherBytes,
    int AnswerTokens, FormRoom Told, FormRoom Held)
{
    /// <summary>
    /// The limits a program runs with. Claude takes a picture of 10 MB once it is written as text, which makes it a
    /// third larger, so 7 MiB is the most that fits.
    /// </summary>
    // A model counts letters badly, so it is told of less room than an answer may take before it is refused.
    public static ReadingLimits Default { get; } = new(OnePicture: TimeSpan.FromSeconds(20),
        SeveralPictures: TimeSpan.FromSeconds(30), PictureBytes: 7 * 1024 * 1024, TogetherBytes: 20 * 1024 * 1024,
        AnswerTokens: 4000, Told: new FormRoom(Lines: 12, Letters: 200), Held: new FormRoom(Lines: 18, Letters: 300));

    /// <summary>How long the model may take over this many pictures.</summary>
    public TimeSpan TimeFor(int pictures) => pictures == 1 ? OnePicture : SeveralPictures;

    /// <summary>Whether each of these pictures, and all of them together, are small enough to send.</summary>
    public bool Allows(IReadOnlyList<ReadOnlyMemory<byte>> pictures) =>
        pictures.All(picture => picture.Length <= PictureBytes)
        && pictures.Sum(picture => (long)picture.Length) <= TogetherBytes;
}

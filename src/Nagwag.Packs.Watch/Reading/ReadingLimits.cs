using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Ranges;
using Nagwag.Packs.Watch.Marks.Scales;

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
    // A model counts letters badly, so it is told of less room than a line may take before its end is cut off.
    public static ReadingLimits Default { get; } = new(OnePicture: TimeSpan.FromSeconds(20),
        SeveralPictures: TimeSpan.FromSeconds(30), PictureBytes: 7 * 1024 * 1024, TogetherBytes: 20 * 1024 * 1024,
        AnswerTokens: 4000, Told: new FormRoom(Lines: 12, Letters: 200), Held: new FormRoom(Lines: 18, Letters: 300));

    /// <summary>The longest side, in pixels, of the small copy that is read at first sight.</summary>
    public int FirstSide { get; init; } = 1152;

    /// <summary>The bounds of that side, and of <see cref="LookSide"/> when there is one.</summary>
    public static AllowedRange<int> FirstSideRange { get; } = new(512, 2576);

    /// <summary>
    /// The longest side, in pixels, of the copy that is read for a look the program begins; none has every photo go
    /// out as it was taken. A smaller one is read sooner, and somebody small or far may be missed in it.
    /// </summary>
    public int? LookSide { get; init; }

    /// <summary>
    /// The longest side, in pixels, of each photo of a packet but the newest, where they go one by one; none has them
    /// as large as <see cref="LookSide"/>. They only show how somebody moved, so they may be read sooner.
    /// </summary>
    public int? EarlierSide { get; init; }

    /// <summary>The bounds of <see cref="EarlierSide"/> when there is one.</summary>
    public static AllowedRange<int> EarlierSideRange { get; } = new(512, 2576);

    /// <summary>
    /// Whether that size holds for every reading, a person's own question too, so no photo goes out at full size. It
    /// is for a model on the person's own computer, which is slow over a large photo.
    /// </summary>
    public bool KeepsToLookSide { get; init; }

    /// <summary>How the model says places in a picture, or none when it gives none.</summary>
    public IPlaceWay? Places { get; init; }

    /// <summary>
    /// How hard the model thinks about every picture, whoever asks for the reading; none leaves it to each of them.
    /// </summary>
    public ReasoningEffort? Effort { get; init; }

    /// <summary>
    /// The tokens an answer may have besides, when it lists people one by one: as many as the most that are read take.
    /// It is no setting, since the list is there to take nothing from the reading before it.
    /// </summary>
    private const int TokensForPeople = 1000;

    /// <summary>
    /// The tokens of an answer that lists people too, never more than a person may set, since a model may take no more.
    /// </summary>
    public int AnswerTokensWithPeople => Math.Min(AnswerTokens + TokensForPeople, AnswerTokensRange.Most);

    /// <summary>The time it may take besides, for the same reason.</summary>
    public static TimeSpan TimeForPeople { get; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The tokens it may have on top of that when it gives places: four numbers for each of the most people that are
    /// read, and the ten other things it is told it may mark.
    /// </summary>
    private const int TokensForPlaces = 1500;

    /// <summary>The tokens of an answer that gives places too, held to the same most.</summary>
    public int AnswerTokensWithPlaces =>
        Math.Min(AnswerTokens + TokensForPeople + TokensForPlaces, AnswerTokensRange.Most);

    /// <summary>The time it may take on top of that for them.</summary>
    public static TimeSpan TimeForPlaces { get; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// How short or long a person may make the time for one picture. The most is for a slow model on their computer.
    /// </summary>
    public static AllowedRange<TimeSpan> OnePictureRange { get; } =
        new(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(90));

    /// <summary>How short or long a person may make the time for several pictures.</summary>
    public static AllowedRange<TimeSpan> SeveralPicturesRange { get; } =
        new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(120));

    /// <summary>The bounds of the biggest picture sent, never more than a model takes.</summary>
    public static AllowedRange<int> PictureBytesRange { get; } = new(3 * 1024 * 1024, 7 * 1024 * 1024);

    /// <summary>The bounds of all the pictures of one request together.</summary>
    public static AllowedRange<int> TogetherBytesRange { get; } = new(7 * 1024 * 1024, 20 * 1024 * 1024);

    /// <summary>The bounds of the longest answer, which is paid for.</summary>
    public static AllowedRange<int> AnswerTokensRange { get; } = new(1000, 8000);

    /// <summary>The bounds of the lines a model is told of.</summary>
    public static AllowedRange<int> ToldLinesRange { get; } = new(4, 18);

    /// <summary>The bounds of the letters a model is told a line may have.</summary>
    public static AllowedRange<int> ToldLettersRange { get; } = new(100, 300);

    /// <summary>The bounds of the lines an answer is held to, never under what a model may be told.</summary>
    public static AllowedRange<int> HeldLinesRange { get; } = new(18, 36);

    /// <summary>The bounds of the letters a line is held to, never under what a model may be told.</summary>
    public static AllowedRange<int> HeldLettersRange { get; } = new(300, 600);

    /// <summary>How long the model may take over this many pictures.</summary>
    public TimeSpan TimeFor(int pictures) => pictures == 1 ? OnePicture : SeveralPictures;

    /// <summary>Whether each of these pictures, and all of them together, are small enough to send.</summary>
    public bool Allows(IReadOnlyList<PictureToRead> pictures) =>
        pictures.All(picture => picture.Jpeg.Length <= PictureBytes)
        && pictures.Sum(picture => (long)picture.Jpeg.Length) <= TogetherBytes;
}

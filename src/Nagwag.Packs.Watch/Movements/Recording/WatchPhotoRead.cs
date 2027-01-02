using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Packs.Watch.Movements.Recording;

/// <summary>The result of one watch reading, paired with the still it was based on.</summary>
/// <param name="Photo">The original still.</param>
/// <param name="Stage">How the watch read or told about the photo.</param>
/// <param name="Marks">The boxes available for this reading.</param>
/// <param name="Explanation">Words available for this reading.</param>
/// <param name="Count">The number of people the first reading counted, when available.</param>
public sealed record WatchPhotoRead(EyePhoto Photo, WatchPhotoStage Stage, LabelledMarks? Marks, string? Explanation,
    int? Count = null)
{
    /// <summary>The extra input and result of an action reading, when this still was sent after a collage.</summary>
    public WatchActionRead? Action { get; init; }

    /// <summary>What the program made of who is there; none where no person finder looks.</summary>
    public WatchVerdict? Verdict { get; init; }

    /// <summary>
    /// Whether no model read anything, so all it holds is what was found and what the program made of who is there.
    /// </summary>
    public bool HasNoReading =>
        this is { Marks: null, Explanation: null, Count: null, Action: null } && (Verdict, Found) is not (null, null);

    /// <summary>The whole of the short form, where that was read. Its words are text from outside.</summary>
    public StoryReading? Story { get; init; }

    /// <summary>What the chat calls the people of that form, in its order.</summary>
    public IReadOnlyList<string> Names { get; init; } = [];

    /// <summary>What was found in the photo before any model read it; none where nothing looked for that.</summary>
    public FoundInPhoto? Found { get; init; }

    /// <summary>Every photo it was based on, in the order they were taken.</summary>
    public IEnumerable<EyePhoto> ListPhotos() => [.. (Action?.Prior ?? []).Select(frame => frame.Photo), Photo];

    /// <summary>Draws this reading's marks on a copy for the person to inspect.</summary>
    public byte[]? DrawMarkedCopy()
    {
        if (Marks is not { All.Count: > 0 }) return null;

        var offered = new OfferedPhoto(Photo, Marks);
        return PhotoMarker.Draw(offered);
    }
}

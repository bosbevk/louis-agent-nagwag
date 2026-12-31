using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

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

    /// <summary>Whether nothing was read, so all it holds is what the program made of who is there.</summary>
    internal bool IsVerdictAlone =>
        this is { Verdict: not null, Marks: null, Explanation: null, Count: null, Action: null };

    /// <summary>Draws this reading's marks on a copy for the person to inspect.</summary>
    public byte[]? DrawMarkedCopy()
    {
        if (Marks is not { All.Count: > 0 }) return null;

        var offered = new OfferedPhoto(Photo, Marks);
        return PhotoMarker.Draw(offered);
    }
}

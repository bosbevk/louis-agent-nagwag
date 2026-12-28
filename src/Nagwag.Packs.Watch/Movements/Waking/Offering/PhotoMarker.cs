using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Pictures.Cutting;
using Nagwag.Pictures.Marking;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Movements.Waking.Offering;

/// <summary>
/// Draws a photo's marks on a copy of it, for the person's eyes alone. That copy never goes to any AI, which would take
/// our lines for something in the picture.
/// </summary>
internal static class PhotoMarker
{
    /// <summary>The copy with its marks. A photo that can't be drawn on is refused.</summary>
    public static byte[] Draw(OfferedPhoto offered)
    {
        var note = MessageText.Format(MarkMessage.Note);
        return PictureMarker.Mark(offered.Photo.Jpeg.ToArray(), offered.Photo.ToPictureToRead().StripRows,
            FindBoxes(offered), note);
    }

    /// <summary>Each mark as a box in the photo's own pixels, above any strip, with its label.</summary>
    public static IReadOnlyList<LabelledBox> FindBoxes(OfferedPhoto offered)
    {
        if (PictureSize.TryRead(offered.Photo.Jpeg.Span) is not { } size) return [];

        var strip = offered.Photo.ToPictureToRead().StripRows;
        return
        [
            .. (offered.Marks?.All ?? [])
                .Select(mark => new LabelledBox(PictureBox.Of(mark.Mark.Area, size, strip), mark.Label))
        ];
    }
}

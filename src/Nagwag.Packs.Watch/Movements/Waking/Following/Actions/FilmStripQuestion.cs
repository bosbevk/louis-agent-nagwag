using Nagwag.Packs.Watch.Movements.Waking.Taking;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Pictures.Collages;
using Nagwag.Pictures.Opening;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Actions;

/// <summary>Makes the question about a few photos that go as one film strip.</summary>
internal static class FilmStripQuestion
{
    private const int FewestPhotos = 2;
    private static readonly TimeSpan HalfASecond = TimeSpan.FromMilliseconds(500);

    /// <summary>How far from half a second two photos may be and still be told as that far apart.</summary>
    private static readonly TimeSpan Slack = HalfASecond / 2;

    /// <summary>
    /// The question with these photos on one strip, or none when too few of them or not the newest can be drawn.
    /// </summary>
    /// <param name="photos">The photos, the oldest first.</param>
    /// <param name="zone">The place's own time zone, for the time over each photo.</param>
    public static DoingQuestion? Of(IReadOnlyList<VisitPhoto> photos, TimeZoneInfo zone)
    {
        if (photos.Count < FewestPhotos) return null;

        try
        {
            var strip = FilmStripMaker.Make([.. photos.Select(one => ToFilm(one, zone))]);
            var drawn = photos.Where(one => !strip.LeftOut.Contains(one.Number)).ToArray();
            if (drawn.Length < FewestPhotos || drawn[^1] != photos[^1]) return null;

            IReadOnlyList<DoingPhoto> sent = [.. drawn.Select(one =>
                new DoingPhoto(one.Number, LocalTimes.WriteWhole(one.At, zone), IsWhole: true))];
            return new DoingQuestion(DoingWay.FilmStrip, sent, [new PictureToRead(strip.Jpeg, null)], Newest: null)
            {
                IsEveryHalfSecond = IsEveryHalfSecond(drawn),
                Columns = strip.Columns
            };
        }
        catch (PictureRefusedException)
        {
            return null;
        }
    }

    /// <summary>Whether no photo is missing between two of these, by the times they were taken.</summary>
    private static bool IsEveryHalfSecond(IReadOnlyList<VisitPhoto> photos) => photos.Zip(photos.Skip(1))
        .All(pair => (pair.Second.At - pair.First.At - HalfASecond).Duration() < Slack);

    /// <summary>The photo as it was taken, with its own time over it.</summary>
    private static CollagePhoto ToFilm(VisitPhoto one, TimeZoneInfo zone)
    {
        var photo = one.Photo.ToPictureToRead();
        return new CollagePhoto(one.Number, LocalTimes.WriteWhole(one.At, zone), photo.Jpeg.ToArray(), photo.StripRows,
            Boxes: []);
    }
}

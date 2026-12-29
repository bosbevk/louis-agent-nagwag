using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.First;

namespace Nagwag.Packs.Watch.Movements.Story;

/// <summary>
/// The first word about a new visit: the turn's one photo, taken now without asking the AI, and what a small copy of it
/// shows at first sight. The AI's turn goes on with that same photo.
/// </summary>
/// <param name="photographer">What takes the photo.</param>
/// <param name="reader">What reads the small copy of it.</param>
/// <param name="photos">How long a photo by itself may take.</param>
internal sealed class FirstLook(EyePhotographer photographer, PictureReader reader, EventPhotoLimits photos)
{
    /// <summary>
    /// The turn's photo and who is in it; none when no photo came or it shows nobody, since that is never told.
    /// </summary>
    public async Task<(EyePhoto Photo, FirstSight Sight)?> LookAsync(PhotoAttempt attempt, CancellationToken stop)
    {
        var photo = await attempt.TakeOnceAsync(
            () => photographer.TakeByItselfAsync(photos.UntilAsked, photos.Try, attempt, stop));
        if (photo is null) return null;

        var sight = await reader.ReadFirstAsync(photo.ToPictureToRead(), stop);
        return sight.Count > 0 ? (photo, sight) : null;
    }
}

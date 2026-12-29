using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Reading.Failures;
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
    /// <summary>How little thinking the model was found to take, for as long as the chat runs.</summary>
    private ReasoningEffort _effort = ReasoningEffort.None;

    /// <summary>
    /// The turn's photo and who is in it; none when no photo came or it shows nobody, since that is never told.
    /// </summary>
    /// <param name="attempt">The turn's one photo.</param>
    /// <param name="thinksNow">Is told once, when the model turns out to take no request without thinking.</param>
    /// <param name="stop">Cancelled once nobody waits for it any more.</param>
    public async Task<(EyePhoto Photo, FirstSight Sight)?> LookAsync(PhotoAttempt attempt, Action thinksNow,
        CancellationToken stop)
    {
        var photo = await attempt.TakeOnceAsync(
            () => photographer.TakeByItselfAsync(photos.UntilAsked, photos.Try, attempt, stop));
        // Quiet may have come while the photo was taken, and then it goes to no model.
        if (photo is null || attempt.IsHushed) return null;

        var sight = await ReadAsync(photo.ToPictureToRead(), thinksNow, stop);
        return sight.Count > 0 ? (photo, sight) : null;
    }

    /// <summary>
    /// Reads the photo with no thinking. A model that always thinks may turn that down as a bad request, and is then
    /// asked with the least there is, now and from here on.
    /// </summary>
    private async Task<FirstSight> ReadAsync(PictureToRead picture, Action thinksNow, CancellationToken stop)
    {
        try
        {
            return await reader.ReadFirstAsync(picture, _effort, stop);
        }
        catch (ReadingFailedException failed)
            when (failed.Why is ReadingFailure.BadRequest && _effort is ReasoningEffort.None)
        {
            _effort = ReasoningEffort.Low;
            thinksNow();
            return await reader.ReadFirstAsync(picture, _effort, stop);
        }
    }
}

using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Movements.Holding;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.First;

namespace Nagwag.Packs.Watch.Movements.Story;

/// <summary>
/// The first word about a new visit: the turn's one photo, taken now without asking the AI, and what a small copy of it
/// shows at first sight. The AI's turn goes on with that same photo.
/// </summary>
/// <param name="photographer">What takes the photo.</param>
/// <param name="reader">What reads the small copy of it.</param>
/// <param name="photos">How long a photo by itself may take.</param>
/// <param name="effort">How hard the reader may think, where it has no effort of its own.</param>
internal sealed class FirstLook(EyePhotographer photographer, PictureReader reader, EventPhotoLimits photos,
    ReasoningEffort effort = ReasoningEffort.None)
{
    private readonly LeastThinking _thinking = reader.Thinking ?? new LeastThinking(effort);

    /// <summary>Where a person asked to keep the evidence of this test.</summary>
    public Action<WatchPhotoRead>? RecordTestRead { get; init; }

    /// <summary>What its photo goes through on its way to the reader.</summary>
    public PassedPhotos Passed { get; init; } = new();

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

        var picture = Passed.Pass(photo, stop);
        var sight = await _thinking.ReadAsync(hard => reader.ReadFirstAsync(picture, hard, stop), thinksNow);
        RecordTestRead?.Invoke(new WatchPhotoRead(photo, WatchPhotoStage.First, sight.Boxes, null, sight.Count));
        return sight.Count > 0 ? (photo, sight) : null;
    }
}

using Microsoft.Extensions.AI;

namespace Nagwag.Packs.Watch.Reading.Doing.Asking;

/// <summary>
/// All that goes to a model to have it say what is done: the small photos, as one collage or one by one, and the newest
/// photo whole. No list of people goes with them, and no story.
/// </summary>
/// <param name="Way">How the small photos are sent.</param>
/// <param name="Photos">The small photos, the oldest first.</param>
/// <param name="Small">Their pictures: the one collage, or one for each, in the same order.</param>
/// <param name="Newest">The newest photo, whole.</param>
/// <param name="Effort">How much the model may think. None is the quickest.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record DoingQuestion(DoingWay Way, IReadOnlyList<DoingPhoto> Photos, IReadOnlyList<PictureToRead> Small,
    PictureToRead Newest, ReasoningEffort Effort = ReasoningEffort.None)
{
    /// <summary>Whether there is a photo to ask about, and as many pictures as its way takes.</summary>
    public bool HasItsPictures =>
        Photos.Count > 0 && Small.Count == (Way == DoingWay.Collage ? 1 : Photos.Count);
}

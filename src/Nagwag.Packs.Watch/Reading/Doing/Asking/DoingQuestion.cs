using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Reading.CloseUps;

namespace Nagwag.Packs.Watch.Reading.Doing.Asking;

/// <summary>
/// All that goes to a model to have it say what is done: a collage of the small photos and the newest one whole after
/// it, or all of them on one film strip or one by one. No list of people goes with them, and no story.
/// </summary>
/// <param name="Way">How the small photos are sent.</param>
/// <param name="Photos">The small photos, the oldest first. Without a collage, the newest is the last of them.</param>
/// <param name="Small">Their pictures: the one collage or strip, or one for each, in the same order.</param>
/// <param name="Newest">The newest photo, whole, beside a collage; none when it is among the small ones.</param>
/// <param name="Effort">How much the model may think. None is the quickest.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record DoingQuestion(DoingWay Way, IReadOnlyList<DoingPhoto> Photos, IReadOnlyList<PictureToRead> Small,
    PictureToRead? Newest, ReasoningEffort Effort = ReasoningEffort.None)
{
    /// <summary>The close-ups that go along, each from one of the photos; none where nothing was found.</summary>
    public IReadOnlyList<CloseUp> CloseUps { get; init; } = [];

    /// <summary>Whether each photo was taken half a second after the one before it.</summary>
    public bool IsEveryHalfSecond { get; init; }

    /// <summary>How many photos stand side by side on its film strip; none without one.</summary>
    public int? Columns { get; init; }

    /// <summary>The same photos one by one, for a film strip that no close-up goes with.</summary>
    public DoingQuestion? OneByOne { get; init; }

    /// <summary>Whether there is a photo to ask about, and as many pictures as its way takes.</summary>
    public bool HasItsPictures => Photos.Count > 0 && Way switch
    {
        DoingWay.Collage => Small.Count == 1 && Newest is not null,
        DoingWay.FilmStrip => Small.Count == 1 && Newest is null,
        _ => Small.Count == Photos.Count && Newest is null
    };

    /// <summary>
    /// The question with these close-ups. A model easily misses somebody on a film strip that none goes with, so its
    /// photos then go one by one.
    /// </summary>
    public DoingQuestion WithCloseUps(IReadOnlyList<CloseUp> closeUps) => closeUps.Count == 0 && OneByOne is { } photos
        ? photos
        : this with { CloseUps = closeUps };

    /// <summary>Every picture that is sent, in its order.</summary>
    public IReadOnlyList<PictureToRead> ListPictures() =>
        [.. Small, .. Newest is null ? [] : (PictureToRead[])[Newest], .. CloseUps.Select(one => one.Picture)];
}

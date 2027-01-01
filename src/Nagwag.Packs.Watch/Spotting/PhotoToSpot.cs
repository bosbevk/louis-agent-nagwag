using Nagwag.Packs.Watch.Reading;

namespace Nagwag.Packs.Watch.Spotting;

/// <summary>
/// One whole photo to look at, with the caller's own number for it and when it was taken. A part of a photo is refused,
/// since a box is told in shares of the whole view.
/// </summary>
public sealed record PhotoToSpot
{
    /// <summary>Refuses a part of a photo.</summary>
    /// <exception cref="ArgumentException">The picture shows one part of what the camera sees.</exception>
    public PhotoToSpot(
        long number, PictureToRead picture, DateTimeOffset? takenAt, SpotterCare care = SpotterCare.AllPieces)
    {
        if (picture.IsPart)
            throw new ArgumentException(null, nameof(picture));

        Number = number;
        Picture = picture;
        TakenAt = takenAt;
        Care = care;
    }

    /// <summary>The caller's own count of the photo, which its answer carries back.</summary>
    public long Number { get; }

    /// <summary>The photo, with what its Eye told of a strip under it.</summary>
    public PictureToRead Picture { get; }

    /// <summary>When the Eye says it took it, or none. It is only carried along, never used for a time limit.</summary>
    public DateTimeOffset? TakenAt { get; }

    /// <summary>
    /// Says that somebody waits for another look. Only a look with one may take longer than others, until it says so.
    /// </summary>
    public CancellationToken? GivesWay { get; init; }

    /// <summary>Hears that its look begins, once it waits behind nobody else's. It never waits.</summary>
    internal Action? Begins { get; init; }

    /// <summary>How much of the photo to go through: all of it.</summary>
    public SpotterCare Care { get; }
}

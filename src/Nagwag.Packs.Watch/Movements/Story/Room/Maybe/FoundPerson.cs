using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Maybe;

/// <summary>Somebody the person finder has in a photo.</summary>
/// <param name="Area">Where.</param>
/// <param name="Score">How sure it is, from 0 to 1.</param>
/// <param name="Track">The number it follows them by; none when it doesn't.</param>
/// <param name="MayBeAnimal">Whether it may as well be the animal they are drawn in.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record FoundPerson(ViewArea Area, double Score, long? Track, bool MayBeAnimal)
{
    /// <summary>The score from which a box is more likely somebody than not.</summary>
    private const double LikelyScore = 0.5;

    /// <summary>Whether the finder takes it for a person more likely than for nobody.</summary>
    public bool IsLikely => this is { MayBeAnimal: false, Score: >= LikelyScore };

    /// <summary>Whether this one of another photo is followed as the same, or stands at the same place.</summary>
    public bool IsLike(FoundPerson other) =>
        (Track is { } track && track == other.Track) || Overlap.AreAlike(Area, other.Area);

    /// <summary>How far it is between the middles of this one and that one, as a share of the picture.</summary>
    public double CountStepTo(FoundPerson other) => double.Hypot(
        Area.Left + Area.Width / 2 - other.Area.Left - other.Area.Width / 2,
        Area.Top + Area.Height / 2 - other.Area.Top - other.Area.Height / 2);

    /// <summary>The one in this box of a still.</summary>
    public static FoundPerson Of(StillFinds finds, SpottedBox box) =>
        new(box.Area, box.Score, finds.FindTrack(box), box.MayBeAnimal);

    /// <summary>Everybody on a still; nobody on one that wasn't looked at.</summary>
    public static IReadOnlyList<FoundPerson> ListIn(StillFinds? finds) => finds is null
        ? []
        : [.. finds.Boxes.Where(box => box.Kind is SpottedKind.Person).Select(box => Of(finds, box))];
}

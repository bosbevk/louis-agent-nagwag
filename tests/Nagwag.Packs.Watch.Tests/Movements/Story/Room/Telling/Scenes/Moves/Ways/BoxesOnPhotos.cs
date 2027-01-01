using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Legs;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Telling.Scenes.Moves.Ways;

/// <summary>Photos half a second apart with boxes written by hand, in percent of the view.</summary>
internal static class BoxesOnPhotos
{
    private static readonly DateTimeOffset Start = new(2026, 12, 31, 18, 20, 0, TimeSpan.Zero);

    /// <summary>When the photo of this number was taken.</summary>
    public static DateTimeOffset At(int photo) => Start.AddSeconds(photo * 0.5);

    /// <summary>A person by the middle of their box, their feet, and how high and wide they are.</summary>
    public static SpottedBox Person(double middle, double feet = 80, double height = 40, double width = 8) =>
        new(SpottedKind.Person, Place(middle, feet, height, width), 0.9);

    /// <summary>A car by the same.</summary>
    public static SpottedBox Car(double middle, double feet = 70, double height = 20, double width = 30) =>
        new(SpottedKind.Vehicle, Place(middle, feet, height, width), 0.9);

    /// <summary>A photo that was looked at, with these boxes on it.</summary>
    public static FoundAt Photo(int number, params SpottedBox[] boxes)
    {
        var people = boxes.Where(box => box.Kind is not SpottedKind.Vehicle).ToList();
        var cars = boxes.Where(box => box.Kind is SpottedKind.Vehicle)
            .Select(box => new SpottedThing(ThingKind.Car, box.Area, box.Score)).ToList();
        var spotted = new Spotted(number, At(number), people, false, SpotterCare.AllPieces, []) { Things = cars };
        return new FoundAt(At(number), new StillFinds(spotted, null));
    }

    /// <summary>A photo the finder couldn't look at.</summary>
    public static FoundAt NotLookedAt(int number) =>
        new(At(number), new StillFinds(new NotSpotted(number, At(number), SpotterFailure.Failed, null), null));

    /// <summary>This many photos, each with the boxes made for its number.</summary>
    public static IReadOnlyList<FoundAt> InARow(int count, Func<int, SpottedBox[]> boxes) =>
        [.. Enumerable.Range(0, count).Select(number => Photo(number, boxes(number)))];

    /// <summary>Each way in a few words, such as "Right" or "Left Nearer, still"; "?" when it can't be told.</summary>
    public static string[] Tell(IEnumerable<FoundAt> photos) =>
    [
        .. SeenWays.Find(photos).Select(way =>
            way.CanTell ? string.Join(", ", way.Legs.Select(Tell)) : "?")
    ];

    private static string Tell(MoveLeg leg) => (leg.Across, leg.Depth) switch
    {
        (MoveAcross.None, MoveDepth.None) => "still",
        (MoveAcross.None, var depth) => $"{depth}",
        (var across, MoveDepth.None) => $"{across}",
        var (across, depth) => $"{across} {depth}"
    };

    /// <summary>The box of these, cut off where the view ends.</summary>
    private static ViewArea Place(double middle, double feet, double height, double width) =>
        SpottedBox.PlaceOf((middle - width / 2) / 100, (feet - height) / 100, (middle + width / 2) / 100, feet / 100);
}

using System.Globalization;
using System.Text.RegularExpressions;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>
/// Where the person finder had a vehicle in the last look, of the visit before too, so a car that came is told from one
/// that was parked there. It goes by the boxes alone, since the same yard looks otherwise by night.
/// </summary>
internal sealed partial class VehiclesBefore
{
    /// <summary>The least score of a vehicle that may be told as one that came. A gate may be a faint one.</summary>
    private const double SureScore = 0.5;

    /// <summary>
    /// The share two boxes have in common when they are of one car. It is low, since the finder may have only a part
    /// of a car in one photo and all of it in the next.
    /// </summary>
    private const double SameCar = 0.3;

    /// <summary>How much two sizes may differ when a view that moved shows the same car elsewhere.</summary>
    private const double SameSize = 0.15;

    /// <summary>How many degrees the camera may face otherwise and still show the same view.</summary>
    private const double SameView = 1;

    /// <summary>Held for each look, since one that was left behind may end beside another.</summary>
    private readonly Lock _gate = new();

    private (IReadOnlyList<ViewArea> Places, string Said)? _last;

    /// <summary>
    /// The description with each car marked that came since the last look, which the next one is held against this one
    /// for. None came when nothing looked before, or when the camera faced elsewhere then.
    /// </summary>
    /// <param name="story">The description, held against the finder.</param>
    /// <param name="described">How many vehicles the model had in it before that.</param>
    /// <param name="photo">The photo of this look.</param>
    /// <param name="finds">What the finder found on it; none when it was too late, and then nothing changes.</param>
    public StoryReading MarkNew(StoryReading story, int described, EyePhoto photo, StillFinds? finds)
    {
        if (finds?.Answer is not Spotted { Vehicles: { } found }) return story;

        lock (_gate)
        {
            var before = _last is var (stood, said) && !HasTurned(said, photo.Said) ? stood : null;
            var now = ListWhole(found);
            List<ViewArea> came = before is null ? [] : ListNew(before, now);
            List<ViewArea> untold = [.. came];
            List<StoryOther> others = [.. story.Others];
            // One the visit doesn't know yet is sooner the one that came.
            foreach (var at in Enumerable.Range(0, others.Count).Where(at => others[at].Kind is OtherKind.Vehicle)
                         .OrderBy(at => others[at].Like is not null).ToList())
            {
                if (FindPlace(others[at].Spot, now, came) is not { } place) continue;

                now.Remove(place);
                if (untold.Remove(place)) others[at] = others[at] with { HasCome = true };
            }

            // One that came and isn't described yet stays new for the next look.
            List<ViewArea> places =
                [.. found.Select(box => box.Area).Where(area => !untold.Exists(one => IsOneCar(one, area)))];
            // A car that the model still has didn't go, though the finder misses it in this photo.
            if (before is not null && described > ListWhole(found).Count)
                places.AddRange(before.Where(one => !places.Exists(area => IsOneCar(one, area))).ToList());
            _last = (places, photo.Said);
            return story with { Others = others };
        }
    }

    /// <summary>Whether a car stands in this photo where the last look had none. It changes nothing.</summary>
    public bool ShowsNew(EyePhoto photo, StillFinds finds)
    {
        if (finds.Answer is not Spotted { Vehicles: { } found }) return false;

        lock (_gate)
            return _last is var (stood, said) && !HasTurned(said, photo.Said) &&
                   ListNew(stood, ListWhole(found)).Count > 0;
    }

    /// <summary>
    /// The cars where none stood. One as large as another that is gone from its place may be that same one in a view
    /// that moved, so it is none of them.
    /// </summary>
    private static List<ViewArea> ListNew(IReadOnlyList<ViewArea> before, IReadOnlyList<ViewArea> now)
    {
        List<ViewArea> gone = [.. before.Where(stood => !now.Any(area => IsOneCar(stood, area)))];
        return
        [
            .. now.Where(area => !before.Any(stood => IsOneCar(stood, area)) &&
                                 !gone.Exists(stood => IsAsLarge(stood, area)))
        ];
    }

    /// <summary>
    /// The car nearest to where a model says one is; in doubt one that stood there before. The model is often wrong
    /// about the place, so the only car of a photo is always the one.
    /// </summary>
    private static ViewArea? FindPlace(StorySpot spot, IReadOnlyList<ViewArea> now, IReadOnlyList<ViewArea> came) =>
        now is [var only]
            ? only
            : now.Where(area => PhotoThirds.Reaches(area, spot))
                .OrderBy(area => CountFrom(spot, area)).ThenBy(came.Contains).FirstOrDefault();

    /// <summary>How far the middle of a place is from the middle of this third of the photo.</summary>
    private static double CountFrom(StorySpot spot, ViewArea area) => spot switch
    {
        StorySpot.Left => Math.Abs(area.Left + area.Width / 2 - 1.0 / 6),
        StorySpot.Middle => Math.Abs(area.Left + area.Width / 2 - 0.5),
        StorySpot.Right => Math.Abs(area.Left + area.Width / 2 - 5.0 / 6),
        _ => 0
    };

    /// <summary>Each car the finder is sure of once, since it may find one whole and in pieces.</summary>
    private static List<ViewArea> ListWhole(IReadOnlyList<SpottedBox> found)
    {
        List<ViewArea> whole = [];
        foreach (var area in found.Where(box => box.Score >= SureScore).Select(box => box.Area)
                     .OrderByDescending(area => area.Width * area.Height))
        {
            if (!whole.Exists(larger => Overlap.IsMostlyOver(larger, area))) whole.Add(area);
        }

        return whole;
    }

    /// <summary>Whether what has this box now is the car that had the other, whole or in part.</summary>
    private static bool IsOneCar(ViewArea before, ViewArea now) =>
        Overlap.CountShare(before, now) >= SameCar ||
        (now.Width * now.Height < before.Width * before.Height && Overlap.IsMostlyOver(before, now));

    private static bool IsAsLarge(ViewArea one, ViewArea other) =>
        Math.Abs(one.Width - other.Width) <= SameSize * one.Width &&
        Math.Abs(one.Height - other.Height) <= SameSize * one.Height;

    /// <summary>Whether the Eye says of both photos where the camera faced, and that differs.</summary>
    private static bool HasTurned(string before, string now) =>
        (Aim.Match(before), Aim.Match(now)) is ({ Success: true } then, { Success: true } here) &&
        (DegreesApart(then, here, "pan") > SameView || DegreesApart(then, here, "tilt") > SameView);

    private static double DegreesApart(Match one, Match other, string angle) => Math.Abs(
        double.Parse(one.Groups[angle].Value, CultureInfo.InvariantCulture) -
        double.Parse(other.Groups[angle].Value, CultureInfo.InvariantCulture));

    /// <summary>"Facing pan 12.5 and tilt -3 degrees", as the Eye says it of a photo.</summary>
    [GeneratedRegex(@"\bpan (?<pan>-?\d{1,4}(?:\.\d{1,6})?) and tilt (?<tilt>-?\d{1,4}(?:\.\d{1,6})?)\b",
        RegexOptions.CultureInvariant)]
    private static partial Regex Aim { get; }
}

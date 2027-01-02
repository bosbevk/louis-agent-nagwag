using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Staying;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Bench.Cli.Photos.Keeping.Saving;

/// <summary>
/// Which photos of an event stay when a person keeps only those with people, animals and moving vehicles. In doubt a
/// photo stays.
/// </summary>
internal static class KeepRule
{
    /// <summary>How sure the person finder has to be of an animal. Of a person no guess is too weak.</summary>
    public const double LeastAnimalScore = 0.3;

    /// <summary>How sure it has to be of a vehicle.</summary>
    public const double LeastVehicleScore = 0.2;

    /// <summary>
    /// The fewest places of a photo it has to look at before its finding nothing counts: the whole view and 5 pieces.
    /// </summary>
    public const int LeastPlaces = 6;

    /// <summary>This event with why each of its photos stays; none when all of that stands there already.</summary>
    public static KeptEvent? Judge(KeptEvent found)
    {
        var moving = new VehicleWays(found.Photos, LeastVehicleScore).ListMoving();
        KeptPhoto[] judged =
            [.. found.Photos.Select((photo, at) => photo with { Stays = FindReason(photo, moving.Contains(at)) })];
        return judged.SequenceEqual(found.Photos) ? null : found with { Photos = judged };
    }

    private static KeepReason FindReason(KeptPhoto photo, bool hasMovingVehicle) => JudgePeople(photo) switch
    {
        PersonVerdict.Person => KeepReason.Person,
        PersonVerdict.Maybe => KeepReason.MaybePerson,
        _ when photo.FoundFaintPerson is true => KeepReason.MaybePerson,
        _ when HasAnimal(photo) => KeepReason.Animal,
        _ when hasMovingVehicle || photo.LookerSawMovingVehicle => KeepReason.MovingVehicle,
        _ when photo.AskedFor => KeepReason.AskedFor,
        _ when !IsChecked(photo) => KeepReason.NotChecked,
        _ => KeepReason.Nothing
    };

    /// <summary>Weighs both by the watch's own rule, where a box of any score is a person found.</summary>
    private static PersonVerdict? JudgePeople(KeptPhoto photo)
    {
        var finder = photo.Found switch
        {
            null => SpotterSaid.NotLooked,
            var found when found.Any(find => !find.IsAnimal()) => SpotterSaid.Person,
            _ => SpotterSaid.None
        };
        return PersonJudge.Judge(finder, photo.Looker ?? ModelSaid.CannotTell);
    }

    private static bool HasAnimal(KeptPhoto photo) => photo.LookerSawAnimal ||
        (photo.Found ?? []).Any(find => find.IsAnimal() && find.Sure >= LeastAnimalScore);

    /// <summary>Whether both looked for all there is to find, and the Looking agent could tell each time.</summary>
    private static bool IsChecked(KeptPhoto photo) => photo is
    {
        Found: not null, FoundVehicles: not null, FoundFaintPerson: not null, PlacesLooked: >= LeastPlaces,
        Looker: not null, LookerWasUnsure: false
    };
}

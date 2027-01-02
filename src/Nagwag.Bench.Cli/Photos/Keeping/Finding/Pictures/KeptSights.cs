using LouisAgent.Choices;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;

/// <summary>
/// Turns what the index has of a photo back into boxes and people, so that it can be drawn on. A word that is none of
/// the program's choices, since somebody changed the file, counts as not known and never gets on a photo.
/// </summary>
internal static class KeptSights
{
    /// <summary>What was found and read on this photo; none when no person finder looked at it.</summary>
    public static KeptSight? Of(KeptPhoto photo)
    {
        if (photo.Found is not { } found) return null;

        var boxes = found.Concat(photo.FoundVehicles ?? []).Select(ToBox).OfType<SpottedBox>().ToList();
        var read = photo.Readings.LastOrDefault(reading => reading.Story is not null);
        return new KeptSight(boxes, read?.Story is { } story ? ToReading(story, read.People, boxes) : null)
        {
            Things = [.. (photo.FoundThings ?? []).Select(ToThing).OfType<SpottedThing>()]
        };
    }

    private static StoryReading ToReading(KeptStory story, int? count, IReadOnlyList<SpottedBox> boxes)
    {
        var people = boxes.Where(box => box.Kind is SpottedKind.Person).ToList();
        // An older event doesn't say whose box it is, and with one person there is no doubt.
        var isOne = people.Count == 1 && story.Persons.Count == 1;
        return new StoryReading(count, story.WordsLeftOut, [.. story.Persons.Select(ToPerson)],
            [.. story.Others.Select(ToOther)], Changed: "", CannotSee: "");

        StoryPerson ToPerson(KeptPerson person)
        {
            var looks = new PersonLooks(Read(person.Clothing, ClothingKind.CannotTell),
                Read(person.Colour, ClothingColour.CannotTell), HatKind.CannotTell, ShoeKind.CannotTell,
                CarriedThing.CannotTell);
            var seen = new DescribedPerson(Read(person.Kind, PersonWord.Person), looks, Like: null)
            {
                Posture = Read(person.Posture, PersonPosture.CannotTell)
            };
            var area = person.Box?.ToArea();
            return new StoryPerson(seen, Read(person.Spot, StorySpot.CannotTell), area, Does: "", Holds: null)
            {
                IsInABox = people.Exists(box => box.Area == area),
                HasOwnBox = person.OwnBox ?? isOne
            };
        }
    }

    private static StoryOther ToOther(KeptOther other) =>
        new(Read(other.Kind, OtherKind.Thing), other.Name, ClothingColour.CannotTell, OtherSize.CannotTell, Like: null,
            IsAnotherOne: false, Read(other.Spot, StorySpot.CannotTell), Area: null, Does: "");

    /// <summary>The box again; none for a kind the program doesn't know, or a place outside the photo.</summary>
    private static SpottedBox? ToBox(KeptFind find)
    {
        if (find.Box.ToArea() is not { } area) return null;
        if (TryRead<AnimalKind>(find.Kind) is { } animal)
            return new SpottedBox(SpottedKind.Animal, area, find.Sure) { Animal = animal };

        // The index has a vehicle by its name, and only as a vehicle where nothing gave one.
        if (TryRead<ThingKind>(find.Kind) is { } vehicle && vehicle.IsVehicle())
            return new SpottedBox(SpottedKind.Vehicle, area, find.Sure) { Name = vehicle.Wire() };

        return TryRead<SpottedKind>(find.Kind) is { } kind ? new SpottedBox(kind, area, find.Sure) : null;
    }

    /// <summary>The thing again; none for a word the program doesn't know, or a place outside the photo.</summary>
    private static SpottedThing? ToThing(KeptFind find) =>
        find.Box.ToArea() is { } area && TryRead<ThingKind>(find.Kind) is { } kind && !kind.IsVehicle()
            ? new SpottedThing(kind, area, find.Sure)
            : null;

    private static TChoice Read<TChoice>(string word, TChoice otherwise) where TChoice : struct, Enum =>
        TryRead<TChoice>(word) ?? otherwise;

    private static TChoice? TryRead<TChoice>(string word) where TChoice : struct, Enum =>
        Enum.GetValues<TChoice>().Cast<TChoice?>().FirstOrDefault(choice => choice!.Value.Wire() == word);
}

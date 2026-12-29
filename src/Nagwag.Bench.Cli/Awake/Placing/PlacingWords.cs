using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages.Awake;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Placing;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.First;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Bench.Cli.Awake.Placing;

/// <summary>
/// The program's own sentences of whoever has no number yet, since the watchman can't tell if they are one of before,
/// and of whoever got a new one after that.
/// </summary>
internal static class PlacingWords
{
    /// <summary>These words, if any, and after them a sentence for each of these people.</summary>
    public static string AddTo(string? said, IEnumerable<SeenPerson> people)
    {
        string[] before = said is null ? [] : [said];
        return string.Join(' ', [.. before, .. people.Select(Tell)]);
    }

    /// <summary>The sentence of one of them.</summary>
    private static string Tell(SeenPerson person)
    {
        if (person.MayBeAnimal) return TellMayBeAnimal(person.Where);

        if (person.HasWaited)
        {
            var nobody = TellThem(person.IsNot, PlacingText.ItIsNotThem, PlacingText.NotSeenBefore);
            var known = new NowKnownHoles(nobody, person.TellName());
            return MessageText.Format(NewFor(person.Word), known);
        }

        var doubt = TellThem(person.MayBe, PlacingText.ItIsThem, PlacingText.SeenBefore);
        if (person.Where is not { } where)
        {
            var somebody = new NotPlacedHoles(person.Word.Wire(), doubt);
            return MessageText.Format(PlacingText.NotPlaced, somebody);
        }

        var there = new NotPlacedThereHoles(person.Word.Wire(), WhereIs(where), doubt);
        return MessageText.Format(PlacingText.NotPlacedThere, there);
    }

    /// <summary>The sentence of somebody who may as well be an animal, and where they are if that is known.</summary>
    private static string TellMayBeAnimal(FirstPlace? where)
    {
        if (where is not { } place) return MessageText.Format(PlacingText.MayBeAnimal);

        var there = new ThereHoles(WhereIs(place));
        return MessageText.Format(PlacingText.MayBeAnimalThere, there);
    }

    /// <summary>The words about those of before: with their names, or without when there are none to tell.</summary>
    private static string TellThem(string? names, PlacingText named, PlacingText nameless)
    {
        if (names is null) return MessageText.Format(nameless);

        var them = new TheirNamesHoles(names);
        return MessageText.Format(named, them);
    }

    /// <summary>A place in the photo in words.</summary>
    public static string WhereIs(FirstPlace place) => MessageText.Format(place switch
    {
        FirstPlace.Left => FirstSightText.Left,
        FirstPlace.Right => FirstSightText.Right,
        _ => FirstSightText.Middle
    });

    /// <summary>Which sentence gives somebody who is called this their number.</summary>
    private static PlacingText NewFor(PersonWord word) => word switch
    {
        PersonWord.Man => PlacingText.HeIsNew,
        PersonWord.Woman => PlacingText.SheIsNew,
        _ => PlacingText.TheyAreNew
    };
}

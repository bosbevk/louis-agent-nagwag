using LouisAgent.Choices;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using Nagwag.Packs.Watch.Reading.Story.Counting;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks.Short;

/// <summary>
/// Finds who somebody is and what they wear in the words of the short answer, for a photo whose description lists
/// nobody. Only the form's own choices are taken from them, so no word of the model's reaches the person.
/// </summary>
internal static class ShortWords
{
    /// <summary>The words that may stand between a colour and the garment it is of.</summary>
    private static readonly string[] Between = ["hooded", "leather", "denim", "winter", "rain", "padded", "puffer"];

    /// <summary>The description with the one person of the short answer, where it has none itself.</summary>
    /// <param name="story">The description, or what stands in for it.</param>
    /// <param name="count">The short answer; none when it failed.</param>
    public static StoryReading AddTo(StoryReading story, CountReading? count) =>
        count is { Count: 1 } && story is { Persons.Count: 0, MostPeople: <= 1, WritingToYou: false } &&
        Find(count.What) is { } person
            ? story with { Persons = [person] }
            : story;

    /// <summary>Somebody in one garment of one colour; none when the words say less, or more than that.</summary>
    private static StoryPerson? Find(string what)
    {
        string[] words =
        [
            .. new string([.. what.ToLowerInvariant().Select(one => char.IsLetter(one) ? one : ' ')])
                .Replace("gray", ClothingColour.Grey.Wire(), StringComparison.Ordinal)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        ];
        PersonLooks[] worn =
            [.. Enumerable.Range(1, Math.Max(0, words.Length - 1)).Select(FindWorn).OfType<PersonLooks>()];
        if (worn is not [var looks]) return null;

        var who = words.Select(Read<PersonWord>).FirstOrDefault(word => word is not null) ?? PersonWord.Person;
        return new StoryPerson(new DescribedPerson(who, looks, Like: null), StorySpot.CannotTell, Area: null, Does: "",
            Holds: null);

        // "Blue dress", and "red hooded jacket" with one word between.
        PersonLooks? FindWorn(int at)
        {
            if (Read<ClothingKind>(words[at]) is not { } garment) return null;

            var colourAt = Between.Contains(words[at - 1]) ? at - 2 : at - 1;
            if (colourAt < 0 || Read<ClothingColour>(words[colourAt]) is not { } colour) return null;

            // One in "blue and white" has no one colour.
            var isOfTwo = colourAt > 1 && words[colourAt - 1] == "and" &&
                          Read<ClothingColour>(words[colourAt - 2]) is not null;
            return isOfTwo ? null : new PersonLooks(garment, colour, HatKind.CannotTell, ShoeKind.CannotTell,
                CarriedThing.CannotTell);
        }
    }

    /// <summary>The choice this word is; none for another word, and for one that says nothing.</summary>
    private static TChoice? Read<TChoice>(string word) where TChoice : struct, Enum =>
        word is "other" or "mixed"
            ? null
            : Enum.GetValues<TChoice>().Cast<TChoice?>().FirstOrDefault(choice => choice!.Value.Wire() == word);
}

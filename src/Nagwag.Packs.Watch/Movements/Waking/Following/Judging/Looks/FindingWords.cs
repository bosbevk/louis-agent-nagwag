using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.Finding;
using Nagwag.Packs.Watch.Messages.Finding.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Counting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Looks;

/// <summary>What each helper found in a photo, in the few words the person reads behind its name.</summary>
internal static class FindingWords
{
    /// <summary>Whether the person finder sees anybody. One that didn't look can't tell.</summary>
    public static HelperSight SightOf(StillFinds? finds) => finds switch
    {
        not { HasLooked: true } => HelperSight.CannotTell,
        { Boxes.Count: 0 } => HelperSight.Nobody,
        _ when finds.Boxes.Any(box => box.Kind is SpottedKind.Person) => HelperSight.Somebody,
        _ => HelperSight.OnlyAnAnimal
    };

    /// <summary>Whether the model sees anybody, by its short answer.</summary>
    public static HelperSight SightOf(CountReading? count) => count?.Count switch
    {
        null => HelperSight.CannotTell,
        0 => NamesAnAnimal(count.What) ? HelperSight.OnlyAnAnimal : HelperSight.Nobody,
        _ => HelperSight.Somebody
    };

    /// <summary>How many people the finder has; none when it didn't look.</summary>
    public static int? CountPeople(StillFinds? finds) => finds is { HasLooked: true }
        ? finds.Boxes.Count(box => box.Kind is SpottedKind.Person)
        : null;

    /// <summary>What a model calls an animal beside those the finder knows.</summary>
    private static readonly string[] OtherAnimals =
    [
        "animal", "puppy", "kitten", "goat", "pig", "monkey", "baboon", "donkey", "buck", "rabbit", "fox", "jackal",
        "rat", "snake", "chicken", "duck", "goose", "owl"
    ];

    /// <summary>Whether these words of a model's name an animal, one or several.</summary>
    private static bool NamesAnAnimal(string what) =>
        what.ToLowerInvariant().Split([' ', ',', '.', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Any(word => IsAnAnimal(word) || (word.EndsWith('s') && IsAnAnimal(word[..^1])));

    private static bool IsAnAnimal(string word) =>
        OtherAnimals.Contains(word) || Enum.GetValues<AnimalKind>().Any(kind => kind.Wire() == word);

    /// <summary>What the person finder has.</summary>
    public static string Tell(StillFinds? finds)
    {
        if (finds is not { HasLooked: true }) return MessageText.Format(FindingMessage.NotLooked);

        var people = finds.Boxes.Where(box => box.Kind is SpottedKind.Person).ToList();
        if (people.Count == 0)
            return finds.Boxes.Count == 0 ? CountWords.Tell(0) : MessageText.Format(FindingMessage.OnlyAnAnimal);
        if (people.TrueForAll(box => box.MayBeAnimal)) return MessageText.Format(FindingMessage.PersonOrAnimal);

        var found = new FoundSureHoles(CountWords.Tell(people.Count),
            (int)Math.Round(people.Max(box => box.Score) * 100));
        return MessageText.Format(people.Count == 1 ? FindingMessage.OneFound : FindingMessage.SeveralFound, found);
    }

    /// <summary>
    /// What the model answered to the short question; none stands for no answer. What it says of somebody nobody is
    /// sure of is left out.
    /// </summary>
    public static string Tell(CountReading? count, PersonVerdict? verdict)
    {
        if (count is null) return MessageText.Format(FindingMessage.NoAnswer);
        if (count.Count is not { } people)
        {
            return MessageText.Format(count.Seen switch
            {
                PhotoClearness.TooDark => FindingMessage.TooDark,
                PhotoClearness.TooBlurred => FindingMessage.TooBlurred,
                _ => FindingMessage.CannotTell
            });
        }

        var mayTell = verdict is PersonVerdict.Person || !MarkKinds.MayMeanAPerson(count.What);
        return With(CountWords.Tell(people), mayTell ? count.What : "");
    }

    /// <summary>What the full description adds to the short answer; none when that is nothing.</summary>
    public static string? TellMore(StoryReading story, CountReading? count)
    {
        // Words that writing in the photo may have given aren't passed on.
        if (story.WritingToYou || story.Persons.Count == 0) return null;

        var hasMore = story.MostPeople > (count?.People ?? 0);
        var isDressed = story.Persons.Any(person => person.Seen.Looks.TellClothing().Length > 0);
        return hasMore || isDressed
            ? With(CountWords.Tell(story.MostPeople), string.Join("; ", story.Persons.Select(TellOne)))
            : null;
    }

    /// <summary>One person, by what a model said of them.</summary>
    public static string TellOne(StoryPerson person)
    {
        string[] known =
        [
            person.Seen.Word.Wire(), person.Seen.Looks.TellClothing(), StateWords.Tell(Sighting.SightingOf(person))
        ];
        return string.Join(", ", known.Where(words => words.Length > 0));
    }

    private static string With(string people, string what)
    {
        if (what.Length == 0) return people;

        var counted = new CountedWithHoles(people, what);
        return MessageText.Format(FindingMessage.CountedWith, counted);
    }
}

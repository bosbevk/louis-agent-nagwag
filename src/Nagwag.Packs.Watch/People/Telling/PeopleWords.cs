using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.AwakeTool.Holes;
using Nagwag.Packs.Watch.Messages.ViewTool;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.People.Telling;

/// <summary>
/// What the AI hears of the people in a photo by name, the same for the watch's photo as for one the person asked for.
/// All of it is our own words and the form's choices, so it stands outside the frame of what the reader wrote.
/// </summary>
internal static class PeopleWords
{
    /// <summary>One line with everybody's name and looks, from left to right; none when nobody is listed.</summary>
    /// <param name="names">Everybody in the photo.</param>
    /// <param name="wasAskedFor">
    /// Whether the person asked for the photo. The program itself then tells them nothing of somebody without a number,
    /// so the AI has to.
    /// </param>
    public static IReadOnlyList<string> Tell(IReadOnlyList<SeenPerson> names, bool wasAskedFor = false)
    {
        if (names.Count == 0) return [];

        var people = new NamesHoles(string.Join("; ", names.Select(person => TellOne(person, wasAskedFor))));
        return [MessageText.Format(AwakeToolMessage.Names, people)];
    }

    /// <summary>One person: their name, whether they look like one of before, and what is known of them.</summary>
    private static string TellOne(SeenPerson person, bool wasAskedFor) =>
        string.Join(", ", [NameOf(person, wasAskedFor), .. person.Looks.TellKnown()]);

    /// <summary>What they are called, or whom they may be while they have no number.</summary>
    private static string NameOf(SeenPerson person, bool wasAskedFor)
    {
        if (person.MayBeAnimal) return MessageText.Format(AwakeToolMessage.MaybeAnimal);

        if (person.MayBe is { } mayBe)
        {
            var nameless = new NotPlacedHoles(person.Word.Wire(), mayBe);
            return wasAskedFor
                ? MessageText.Format(ViewToolMessage.NotPlaced, nameless)
                : MessageText.Format(AwakeToolMessage.NotPlaced, nameless);
        }

        var name = new PersonNameHoles(person.TellName());
        return wasAskedFor && person.Number is null
            ? MessageText.Format(ViewToolMessage.MaybeSeenBefore, name)
            : MessageText.Format(MessageFor(person), name);
    }

    /// <summary>Which of our sentences names them: with no number, unsure, one of before, or new.</summary>
    private static AwakeToolMessage MessageFor(SeenPerson person) => person switch
    {
        { Number: null } => AwakeToolMessage.MaybeSeenBefore,
        { IsUnsure: true, Word: PersonWord.Man } => AwakeToolMessage.MaybeHim,
        { IsUnsure: true, Word: PersonWord.Woman } => AwakeToolMessage.MaybeHer,
        { IsUnsure: true } => AwakeToolMessage.MaybeThem,
        { IsAgain: true } => AwakeToolMessage.PersonAgain,
        _ => AwakeToolMessage.NewPerson
    };
}

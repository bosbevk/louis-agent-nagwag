using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.AwakeTool.Holes;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.People;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;

/// <summary>
/// What the AI hears of the people in its photo by name. All of it is our own words and the form's choices, so it
/// stands outside the frame of what the reader wrote.
/// </summary>
internal static class PeopleWords
{
    /// <summary>One line with everybody's name and looks, from left to right; none when nobody has a name.</summary>
    public static IReadOnlyList<string> Tell(IReadOnlyList<SeenPerson> names)
    {
        if (names.Count == 0) return [];

        var people = new NamesHoles(string.Join("; ", names.Select(TellOne)));
        return [MessageText.Format(AwakeToolMessage.Names, people)];
    }

    /// <summary>One person: their name, whether they look like one of before, and what is known of them.</summary>
    private static string TellOne(SeenPerson person)
    {
        var name = new PersonNameHoles(person.TellName());
        var told = MessageText.Format(MessageFor(person), name);
        return string.Join(", ", [told, .. person.Looks.TellKnown()]);
    }

    /// <summary>Which of our sentences names them: unsure, one of before, or new.</summary>
    private static AwakeToolMessage MessageFor(SeenPerson person) => person switch
    {
        { IsUnsure: true, Word: PersonWord.Man } => AwakeToolMessage.MaybeHim,
        { IsUnsure: true, Word: PersonWord.Woman } => AwakeToolMessage.MaybeHer,
        { IsUnsure: true } => AwakeToolMessage.MaybeThem,
        { IsAgain: true } => AwakeToolMessage.PersonAgain,
        _ => AwakeToolMessage.NewPerson
    };
}

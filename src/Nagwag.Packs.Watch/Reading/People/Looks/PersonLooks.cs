using System.Text.Json;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;

namespace Nagwag.Packs.Watch.Reading.People.Looks;

/// <summary>
/// What somebody looks like, in fixed choices alone. No word of the reader's own is in it, so nothing it copied out of
/// a picture is told on with it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record PersonLooks(ClothingKind Clothing, ClothingColour Colour, HatKind Hat, ShoeKind Shoes,
    CarriedThing Carries)
{
    /// <summary>How each choice says that the picture doesn't show it.</summary>
    private static readonly string Unknown = ClothingKind.CannotTell.Wire();

    /// <summary>What is known of it: a few words for each choice that says something.</summary>
    public IReadOnlyList<string> TellKnown()
    {
        (string Part, string Choice)[] all =
        [
            (nameof(Clothing), Clothing.Wire()), (nameof(Colour), Colour.Wire()), (nameof(Hat), Hat.Wire()),
            (nameof(Shoes), Shoes.Wire()), (nameof(Carries), Carries.Wire())
        ];
        return [.. all.Where(look => look.Choice != Unknown).Select(look => TellOne(look.Part, look.Choice))];
    }

    /// <summary>That it is somebody's looks, for a log say, and none of them.</summary>
    public override string ToString() => nameof(PersonLooks);

    /// <summary>One choice after the form's own name for it.</summary>
    private static string TellOne(string part, string choice)
    {
        var look = new LookHoles(JsonNamingPolicy.SnakeCaseLower.ConvertName(part), choice);
        return MessageText.Format(PeopleMessage.Look, look);
    }
}

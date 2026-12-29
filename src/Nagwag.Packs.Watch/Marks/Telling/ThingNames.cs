using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Marks.Telling;

/// <summary>
/// What a thing is called on the photo itself, always in a word of ours. The reader's own words may be copied from a
/// sign or say something against somebody, so they are only told.
/// </summary>
internal static class ThingNames
{
    /// <summary>The words round a name that change nothing about what it is.</summary>
    private static readonly HashSet<string> SaysNothing = new(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "small", "little", "tiny", "big", "large", "huge", "tall", "long", "dark", "light", "bright",
        "black", "white", "grey", "gray", "brown", "beige", "red", "orange", "yellow", "green", "blue", "purple",
        "pink", "gold", "silver", "cell", "mobile"
    };

    /// <summary>
    /// The plain name that is all this mark's name says beside a colour or a size, and otherwise its kind. Writing is
    /// only ever called writing, and somebody is called a person.
    /// </summary>
    public static string NameOf(PhotoMark mark)
    {
        if (mark.Kind.IsPerson() || mark.Kind is MarkKind.Writing) return mark.Kind.Wire();
        if (MarkKinds.IsPersonsName(mark.Name)) return MarkKind.Person.Wire();

        var said = string.Join(' ', mark.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => !SaysNothing.Contains(word)));
        return Enum.GetValues<PlainThing>().Select(thing => thing.Wire())
            .FirstOrDefault(name => name.Equals(said, StringComparison.OrdinalIgnoreCase)) ?? mark.Kind.Wire();
    }
}

using LouisAgent.Choices;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

/// <summary>
/// Somebody the Looking agent saw in a photo. Its fixed choices are kept as words, so a choice that goes away later
/// never makes an old event unreadable.
/// </summary>
/// <param name="Name">What the chat calls them, such as "man 1"; none when it had no name for them.</param>
/// <param name="Kind">A man, a woman, a child or a person.</param>
/// <param name="MayBeAnimal">Whether it couldn't tell if this is a person.</param>
/// <param name="Colour">The colour of their clothes.</param>
/// <param name="Clothing">What they wear.</param>
/// <param name="Hat">What is on their head.</param>
/// <param name="Shoes">What is on their feet.</param>
/// <param name="Carries">What they carry, by a fixed word.</param>
/// <param name="Posture">How they hold themselves.</param>
/// <param name="Spot">Where across the photo they are.</param>
/// <param name="Box">The place itself; none when it gave none.</param>
/// <param name="Does">What they do, in its own words; empty for nothing.</param>
/// <param name="Holds">What is in their hands, in its own words; empty for nothing, none when it can't tell.</param>
internal sealed record KeptPerson(string? Name, string Kind, bool MayBeAnimal, string Colour, string Clothing,
    string Hat, string Shoes, string Carries, string Posture, string Spot, KeptBox? Box, string Does, string? Holds)
{
    /// <summary>What stands behind the words of somebody who may be no person, in the form's own way.</summary>
    private const string Unsure = "may_be_an_animal";

    /// <summary>The form's choices for what isn't there, or couldn't be told.</summary>
    private static readonly string[] NotSeen =
        [HatKind.None.Wire(), HatKind.CannotTell.Wire(), FaceKind.BareFace.Wire()];

    /// <summary>Their hair, by its length and shade; none in an event that was kept without it.</summary>
    public string? Hair { get; init; }

    /// <summary>What is on their face, such as glasses; none likewise.</summary>
    public string? Face { get; init; }

    /// <summary>How old they look; none likewise.</summary>
    public string? Age { get; init; }

    /// <summary>
    /// Whether the person finder's box round them can only be theirs; none without such a box, and in an older event.
    /// </summary>
    public bool? OwnBox { get; init; }

    /// <summary>What is kept of them.</summary>
    public static KeptPerson Of(StoryPerson person, string? name)
    {
        var (seen, looks) = (person.Seen, person.Seen.Looks);
        return new KeptPerson(name, seen.Word.Wire(), seen.IsUnclear, looks.Colour.Wire(), looks.Clothing.Wire(),
            looks.Hat.Wire(), looks.Shoes.Wire(), looks.Carries.Wire(), person.Posture.Wire(), person.Spot.Wire(),
            person.Area is { } area ? KeptBox.Of(area) : null, person.Does, person.Holds)
        {
            Hair = person.Details.Hair.Wire(),
            Face = person.Details.Face.Wire(),
            Age = person.Details.Age.Wire(),
            OwnBox = person.IsInABox ? person.HasOwnBox : null
        };
    }

    /// <summary>
    /// All the words about them in one text, to look for some in. Their number isn't among them, since it is another
    /// one's in another chat, and neither is what nobody could tell.
    /// </summary>
    public string ToWords()
    {
        string?[] all = [Kind, string.Join(' ', Seen([Colour, Clothing])), Hat, Shoes, Carries, Posture, Does, Holds,
            Hair, Face, Age, MayBeAnimal ? Unsure : null];
        return string.Join(", ", Seen(all).Select(word => word.Replace('_', ' ')));

        static IEnumerable<string> Seen(IEnumerable<string?> words) =>
            words.OfType<string>().Where(word => word.Length > 0 && !NotSeen.Contains(word));
    }
}

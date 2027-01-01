using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Hands;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Parsing;

namespace Nagwag.Packs.Watch.Reading.Hands;

/// <summary>What a model says of one person's hands in a close-up. Its words are text from outside.</summary>
/// <param name="Hands">Whether they are seen, and whether something is in them.</param>
/// <param name="Thing">What that is; empty when it isn't clear.</param>
/// <param name="Bag">What is on their back or shoulder; empty when none is seen.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record HandsReading(HandsSeen Hands, string Thing, string Bag)
{
    /// <summary>
    /// The same person, with what the close-up shows in their hands and on their back. It takes the place of what the
    /// whole photo showed only when it names a thing, or clearly sees empty hands.
    /// </summary>
    public StoryPerson Correct(StoryPerson person)
    {
        var holds = AddBag(Hands switch
        {
            HandsSeen.Empty => "",
            HandsSeen.HoldsSomething when Thing.Length > 0 => Thing,
            HandsSeen.HoldsSomething when string.IsNullOrEmpty(person.Holds) =>
                MessageText.Format(HandsMessage.Unclear),
            _ => person.Holds
        });
        var looks = person.Seen.Looks with { Carries = StoryParser.CarriedOf(holds) };
        return person with
        {
            Holds = holds,
            HoldsAtFirst = person.Holds ?? "",
            Seen = person.Seen with { Looks = looks }
        };
    }

    /// <summary>What they hold and the bag, which the whole photo may have shown already.</summary>
    private string? AddBag(string? holds) => holds switch
    {
        _ when Bag.Length == 0 => holds,
        null or "" => Bag,
        _ when holds.Contains(Bag, StringComparison.OrdinalIgnoreCase) => holds,
        _ => $"{holds}, {Bag}"
    };

    /// <summary>That it is about hands, for a log say, and nothing the model said.</summary>
    public override string ToString() => nameof(HandsReading);
}

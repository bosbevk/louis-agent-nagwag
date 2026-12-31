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
    /// <summary>The same person, holding and carrying what the close-up shows.</summary>
    public StoryPerson Correct(StoryPerson person)
    {
        var holds = TellHolds();
        var looks = person.Seen.Looks with { Carries = StoryParser.CarriedOf(holds) };
        return person with
        {
            Holds = holds,
            Seen = person.Seen with { Looks = looks }
        };
    }

    /// <summary>What they hold or carry; empty for nothing, and none when it can't be told.</summary>
    private string? TellHolds() => Hands switch
    {
        HandsSeen.CanNotSee => Bag.Length > 0 ? Bag : null,
        HandsSeen.Empty => Bag,
        _ when Bag.Length == 0 => TellThing(),
        _ => $"{TellThing()}, {Bag}"
    };

    private string TellThing() => Thing.Length > 0 ? Thing : MessageText.Format(HandsMessage.Unclear);

    /// <summary>That it is about hands, for a log say, and nothing the model said.</summary>
    public override string ToString() => nameof(HandsReading);
}

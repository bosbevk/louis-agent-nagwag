using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.Story;
using Nagwag.Packs.Watch.Messages.Story.Holes;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Reading.Story.Asking;

/// <summary>An animal or a thing of an earlier picture, whom a model may hold those in a new one against.</summary>
/// <param name="Number">Its number on the list.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Name">What an earlier look called it, which is text from outside.</param>
/// <param name="Colour">Its main colour.</param>
/// <param name="Size">How big it is.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record ListedOther(int Number, OtherKind Kind, string Name, ClothingColour Colour, OtherSize Size)
{
    /// <summary>Its line on the list, with all that is known of it.</summary>
    public string Tell()
    {
        string[] known = [Kind.Wire(), Name, Colour.Wire(), Size.Wire()];
        var line = new ListedOtherHoles(Number,
            string.Join(", ", known.Where(word => word.Length > 0 && word != OtherSize.CannotTell.Wire())));
        return MessageText.Format(StoryMessage.ListedOther, line);
    }

    /// <summary>That it is something, for a log say, and nothing of it.</summary>
    public override string ToString() => nameof(ListedOther);
}

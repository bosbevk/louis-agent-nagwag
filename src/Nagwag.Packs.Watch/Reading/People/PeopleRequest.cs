using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Messages.Marks;
using Nagwag.Packs.Watch.Messages.Marks.Holes.Asking;
using Nagwag.Packs.Watch.Messages.People;
using Nagwag.Packs.Watch.Messages.People.Holes;
using Nagwag.Packs.Watch.Reading.People.Places;

namespace Nagwag.Packs.Watch.Reading.People;

/// <summary>
/// What we send a model to read one picture and list its people: all that a reading sends, what the list is, and those
/// of earlier pictures in our own words, when there are any.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal static class PeopleRequest
{
    /// <summary>What the frame says the list came from.</summary>
    private const string ListSource = "earlier_pictures";

    /// <summary>The request for this picture.</summary>
    /// <param name="picture">The picture, with what is known of a strip under it.</param>
    /// <param name="listed">Those to hold its people against; with none, nothing is said or asked of them.</param>
    /// <param name="limits">How much may be answered.</param>
    /// <param name="seen">How the model counts places in it, when it is asked for them; none asks for none.</param>
    public static ReadingRequest Build(PictureToRead picture, IReadOnlyList<ListedPerson> listed,
        ReadingLimits limits, PlaceScale? seen = null)
    {
        var plain = ReadingRequest.Build([picture], limits);
        var (system, user) = (plain.Messages[0], plain.Messages[1]);
        var compares = listed.Count > 0;

        var room = new PersonsHoles(PeopleForm.MostTold);
        List<string> instructions = [system.Text, MessageText.Format(PeopleMessage.Persons, room)];
        if (compares) instructions.Add(MessageText.Format(PeopleMessage.Like));
        if (seen is not null)
        {
            var places = new PlacesHoles(seen.TellCounting(), PhotoMarks.Most);
            instructions.Add(MessageText.Format(MarkMessage.Places, places));
        }

        // The list stands after the picture and before the question.
        List<AIContent> contents = [.. user.Contents];
        if (compares) contents.InsertRange(contents.Count - 1, Show(listed));

        var options = plain.Options.Clone();
        (options.MaxOutputTokens, options.ResponseFormat) = seen is null
            ? (limits.AnswerTokensWithPeople, PeopleForm.FormatFor(compares))
            : (limits.AnswerTokensWithPlaces, PlacedForm.FormatFor(compares));
        return new ReadingRequest([
            new ChatMessage(ChatRole.System, string.Join("\n\n", instructions)),
            new ChatMessage(ChatRole.User, contents)
        ], options);
    }

    /// <summary>What the list is, and the list in a frame of its own.</summary>
    private static IEnumerable<AIContent> Show(IReadOnlyList<ListedPerson> listed)
    {
        yield return new TextContent(MessageText.Format(PeopleMessage.ListFollows));

        var source = new OutsideSource(OutsideSourceKind.ToolResult, ListSource);
        var lines = string.Join('\n', listed.Select(person => person.Tell()));
        yield return new TextContent(new OutsideText(source, lines).Framed());
    }
}

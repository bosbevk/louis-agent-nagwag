using System.Net.Mime;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Messages.Reader.Holes;
using Nagwag.Packs.Watch.Reading.Efforts;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading;

/// <summary>
/// What we send a model about some pictures. To read them that is our own fixed words, the pictures, each after its
/// number, and the form to answer in, with no tools and no place for a caller's own words.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal sealed record ReadingRequest(IReadOnlyList<ChatMessage> Messages, ChatOptions Options)
{
    /// <summary>The request for these JPEGs, numbered from 1 in the order they are given.</summary>
    public static ReadingRequest Build(IReadOnlyList<PictureToRead> pictures, ReadingLimits limits)
    {
        var room = new InstructionsHoles(limits.Told.Lines, limits.Told.Letters);
        var instructions = MessageText.Format(ReaderMessage.Instructions, room);

        var question = new TextContent(MessageText.Format(ReaderMessage.Question));
        var system = new ChatMessage(ChatRole.System, instructions);
        var user = new ChatMessage(ChatRole.User, [.. pictures.SelectMany(Show), question]);

        var options = new ChatOptions
        {
            MaxOutputTokens = limits.AnswerTokens,
            ResponseFormat = ReadingForm.Format
        };
        return new ReadingRequest([system, user], options);
    }

    /// <summary>The same request, thought about this hard; without an effort it says nothing of thinking.</summary>
    public ReadingRequest With(ReasoningEffort? effort)
    {
        if (effort is { } hard) Options.Reasoning = new ReasoningOptions { Effort = hard };
        return this;
    }

    /// <summary>The same request, with room for its answer beside the thinking it asks for.</summary>
    public ReadingRequest WithRoomToThink()
    {
        Options.MaxOutputTokens += ThinkingRoom.TokensFor(Options.Reasoning?.Effort ?? ReasoningEffort.None);
        return this;
    }

    /// <summary>
    /// One picture, right after this note about the strip under it when it has one we can believe. A reading and a
    /// question each have their own, since only a reading copies the writing in a photo.
    /// </summary>
    public static IEnumerable<AIContent> ShowWithItsNote(PictureToRead picture, Enum note)
    {
        if (picture.Strip is { } strip && strip.IsUnderThePhoto())
            yield return new TextContent(StripNoteOf(strip, note));
        yield return new DataContent(picture.Jpeg, MediaTypeNames.Image.Jpeg);
    }

    /// <summary>One picture after its label.</summary>
    private static IEnumerable<AIContent> Show(PictureToRead picture, int index) =>
        ShowWithItsNote(picture, ReaderMessage.StripNote).Prepend(new TextContent(LabelOf(index + 1)));

    /// <summary>Tells which rows of a picture are our strip's, in numbers alone and no words of the Eye's.</summary>
    private static string StripNoteOf(StripReply strip, Enum note)
    {
        var rows = new StripNoteHoles(strip.StripRows, strip.PhotoRows + strip.StripRows);
        return MessageText.Format(note, rows);
    }

    /// <summary>What a picture is called in the request, the one place that says it.</summary>
    private static string LabelOf(int number)
    {
        var label = new LabelHoles(number);
        return MessageText.Format(ReaderMessage.Label, label);
    }
}

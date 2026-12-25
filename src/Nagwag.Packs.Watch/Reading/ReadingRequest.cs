using System.Net.Mime;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Messages.Reader.Holes;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Reading;

/// <summary>
/// What a model is sent to read some pictures: our own fixed words, the pictures, each after its number, and the form
/// to answer in. It offers no tools, and there is no place in it for a caller's own words.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal sealed record ReadingRequest(IReadOnlyList<ChatMessage> Messages, ChatOptions Options)
{
    /// <summary>The request for these JPEGs, numbered from 1 in the order they are given.</summary>
    public static ReadingRequest Build(IReadOnlyList<ReadOnlyMemory<byte>> pictures, ReadingLimits limits)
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

    /// <summary>One picture after its label.</summary>
    private static IEnumerable<AIContent> Show(ReadOnlyMemory<byte> jpeg, int index)
    {
        yield return new TextContent(LabelOf(index + 1));
        yield return new DataContent(jpeg, MediaTypeNames.Image.Jpeg);
    }

    /// <summary>What a picture is called in the request, the one place that says it.</summary>
    private static string LabelOf(int number)
    {
        var label = new LabelHoles(number);
        return MessageText.Format(ReaderMessage.Label, label);
    }
}

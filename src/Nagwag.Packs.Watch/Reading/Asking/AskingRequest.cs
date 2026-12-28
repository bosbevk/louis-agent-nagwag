using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Messages.Reader.Holes;

namespace Nagwag.Packs.Watch.Reading.Asking;

/// <summary>
/// What we send a model to answer one question about one picture: our own fixed words, the picture, the question in a
/// frame of its own, and the form to answer in. It offers no tools.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal static class AskingRequest
{
    /// <summary>The request for this picture and this question.</summary>
    public static ReadingRequest Build(PictureToRead picture, PictureQuestion question, ReadingLimits limits)
    {
        var room = new AskerInstructionsHoles(limits.Told.Letters);
        var system = new ChatMessage(ChatRole.System, MessageText.Format(AskerMessage.AskerInstructions, room));
        var user = new ChatMessage(ChatRole.User,
        [
            .. NotesOn(picture),
            .. ReadingRequest.ShowWithItsNote(picture, AskerMessage.AskerStripNote),
            new TextContent(MessageText.Format(AskerMessage.QuestionFollows)),
            new TextContent(question.Framed()),
            new TextContent(MessageText.Format(AskerMessage.AnswerNow))
        ]);

        var options = new ChatOptions
        {
            MaxOutputTokens = limits.AnswerTokens,
            ResponseFormat = AnswerForm.Format
        };
        return new ReadingRequest([system, user], options);
    }

    /// <summary>
    /// What the model is told of the picture before it sees it: that it is a part, or was made lighter.
    /// </summary>
    private static IEnumerable<AIContent> NotesOn(PictureToRead picture)
    {
        if (picture.IsPart) yield return new TextContent(MessageText.Format(AskerMessage.AskerPartNote));
        if (picture.IsLightened) yield return new TextContent(MessageText.Format(AskerMessage.AskerLightenedNote));
    }
}

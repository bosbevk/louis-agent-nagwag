using System.Net.Mime;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Messages.Hands;

namespace Nagwag.Packs.Watch.Reading.Hands;

/// <summary>What we send a model about one person's hands: the close-up, our own words and no tools.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
internal static class HandsRequest
{
    /// <summary>The request for this close-up.</summary>
    public static ReadingRequest Build(PictureToRead closeUp)
    {
        var user = new ChatMessage(ChatRole.User,
        [
            new DataContent(closeUp.Jpeg, MediaTypeNames.Image.Jpeg),
            new TextContent(MessageText.Format(HandsMessage.Question))
        ]);
        var options = new ChatOptions
        {
            MaxOutputTokens = HandsForm.AnswerTokens,
            ResponseFormat = HandsForm.Format
        };
        return new ReadingRequest([user], options);
    }
}

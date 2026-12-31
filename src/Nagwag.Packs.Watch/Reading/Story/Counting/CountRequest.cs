using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Messages.CloseUps;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Reading.CloseUps;

namespace Nagwag.Packs.Watch.Reading.Story.Counting;

/// <summary>
/// What we send a model to hear only who is in one photo: the photo, its close-ups and one question. Nothing said of
/// earlier photos goes along, since a model then tells of people who aren't in this one.
/// </summary>
internal static class CountRequest
{
    /// <summary>Room for the few words and a word for each close-up.</summary>
    private const int AnswerTokens = 150;

    /// <summary>The request for this photo.</summary>
    /// <param name="picture">The photo.</param>
    /// <param name="closeUps">The close-ups of places in it.</param>
    /// <param name="effort">How much the model may think.</param>
    public static ReadingRequest Build(PictureToRead picture, IReadOnlyList<CloseUp> closeUps, ReasoningEffort effort)
    {
        var hasCloseUps = closeUps.Count > 0;
        List<AIContent> user = [];
        if (hasCloseUps) user.Add(new TextContent(MessageText.Format(CloseUpMessage.WholePhoto)));
        user.AddRange(ReadingRequest.ShowWithItsNote(picture, ReaderMessage.StripNote));
        user.AddRange(CloseUpWords.Show(closeUps));
        user.Add(CloseUpWords.Ask(hasCloseUps ? CloseUpMessage.LookQuestion : CloseUpMessage.LookQuestionAlone));

        var options = new ChatOptions
        {
            MaxOutputTokens = AnswerTokens,
            ResponseFormat = CountForm.FormatFor(closeUps.Count),
            Reasoning = new ReasoningOptions { Effort = effort }
        };
        return new ReadingRequest([new ChatMessage(ChatRole.User, user)], options);
    }
}

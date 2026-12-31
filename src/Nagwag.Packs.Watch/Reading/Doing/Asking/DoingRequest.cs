using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Messages.Doing;
using Nagwag.Packs.Watch.Messages.Doing.Holes;
using Nagwag.Packs.Watch.Messages.Reader;

namespace Nagwag.Packs.Watch.Reading.Doing.Asking;

/// <summary>
/// What we send a model to have it say what is done: our own words, the small photos with their numbers and times,
/// and after a collage the newest photo whole. It has no tools, and holds no list of people, no story and no name.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
internal static class DoingRequest
{
    /// <summary>The request for this question.</summary>
    /// <param name="question">What goes along.</param>
    /// <param name="limits">How long the answer may be, and how many things it may tell.</param>
    public static ReadingRequest Build(DoingQuestion question, DoingLimits limits)
    {
        var sent = question.Way == DoingWay.Collage ? DoingMessage.CollageSent : DoingMessage.OneByOneSent;
        var form = MessageText.Format(DoingMessage.Form, new DoingFormHoles(limits.Steps));
        var system = new ChatMessage(ChatRole.System, $"{MessageText.Format(sent)}\n\n{form}");

        List<AIContent> user =
        [
            .. question.Way == DoingWay.Collage ? ShowCollage(question) : ShowOneByOne(question),
            .. question.Newest is { } newest
                ? Show(newest).Prepend(new TextContent(MessageText.Format(DoingMessage.NewestFollows)))
                : [],
            new TextContent(MessageText.Format(DoingMessage.Question))
        ];

        var options = new ChatOptions
        {
            MaxOutputTokens = limits.AnswerTokens,
            ResponseFormat = DoingForm.Format,
            Reasoning = new ReasoningOptions { Effort = question.Effort }
        };
        return new ReadingRequest([system, new ChatMessage(ChatRole.User, user)], options);
    }

    /// <summary>Which photos are in the collage, in words, and then the collage.</summary>
    private static IEnumerable<AIContent> ShowCollage(DoingQuestion question)
    {
        var photos = question.Photos.Select(Tell).Prepend(MessageText.Format(DoingMessage.CollageFollows));
        return Show(question.Small[0]).Prepend(new TextContent(string.Join('\n', photos)));
    }

    /// <summary>Each small picture after its own number and time.</summary>
    private static IEnumerable<AIContent> ShowOneByOne(DoingQuestion question) =>
        question.Photos.Zip(question.Small)
            .SelectMany(one => Show(one.Second).Prepend(new TextContent(Tell(one.First))));

    /// <summary>One photo's number and time, and that it is a whole one when it is.</summary>
    private static string Tell(DoingPhoto photo)
    {
        var whole = photo.IsWhole ? MessageText.Format(DoingMessage.Whole) : "";
        return MessageText.Format(DoingMessage.PhotoAt, new DoingPhotoHoles(photo.Number, photo.Time, whole));
    }

    private static IEnumerable<AIContent> Show(PictureToRead picture) =>
        ReadingRequest.ShowWithItsNote(picture, ReaderMessage.StripNote);
}

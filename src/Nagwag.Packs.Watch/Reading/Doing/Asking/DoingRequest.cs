using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Messages.CloseUps;
using Nagwag.Packs.Watch.Messages.Doing;
using Nagwag.Packs.Watch.Messages.Doing.Holes;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing.Choices;

namespace Nagwag.Packs.Watch.Reading.Doing.Asking;

/// <summary>
/// What we send a model to have it say what is done: our own words, the small photos with their numbers and times,
/// and after a collage the newest photo whole, then the close-ups. It has no tools, and holds no list of people, no
/// story and no name.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
internal static class DoingRequest
{
    /// <summary>Every word for what somebody did, as the model reads them.</summary>
    private static readonly string Kinds = List<DoingKind>();

    /// <summary>The request for this question.</summary>
    /// <param name="question">What goes along.</param>
    /// <param name="limits">How long the answer may be, and how many things it may tell.</param>
    public static ReadingRequest Build(DoingQuestion question, DoingLimits limits)
    {
        var told = new FieldsHoles(limits.Steps, Kinds);
        var fields = MessageText.Format(DoingMessage.Fields, told);
        var people = MessageText.Format(CloseUpMessage.PacketPeople);
        var hasCloseUps = question.CloseUps.Count > 0;

        // The close-ups' own question asks for the form, so its fields stand right behind that.
        List<string> system = [TellWhatIsSent(question), MessageText.Format(DoingMessage.Task)];
        if (!hasCloseUps) system.Add($"{fields}\n{MessageText.Format(CloseUpMessage.Somebody)}\n{people}");
        system.Add(MessageText.Format(DoingMessage.Rules));

        List<AIContent> user =
        [
            .. ShowSmall(question),
            .. question.Newest is { } newest
                ? Show(newest).Prepend(new TextContent(MessageText.Format(DoingMessage.NewestFollows)))
                : [],
            .. CloseUpWords.Show(question.CloseUps),
            hasCloseUps
                ? CloseUpWords.Ask(CloseUpMessage.PacketQuestion, $"{fields}\n{people}")
                : new TextContent(MessageText.Format(DoingMessage.Question))
        ];

        var options = new ChatOptions
        {
            MaxOutputTokens = limits.AnswerTokens,
            ResponseFormat = DoingForm.FormatFor(question.CloseUps.Count, limits.Steps),
            Reasoning = new ReasoningOptions { Effort = question.Effort }
        };
        return new ReadingRequest([
            new ChatMessage(ChatRole.System, string.Join("\n\n", system)), new ChatMessage(ChatRole.User, user)
        ], options);
    }

    /// <summary>All the words of one choice, as the model reads them.</summary>
    private static string List<T>()
        where T : struct, Enum => string.Join(", ", Enum.GetValues<T>().Select(one => $"\"{one.Wire()}\""));

    /// <summary>What the small photos are sent as, in words.</summary>
    private static string TellWhatIsSent(DoingQuestion question) => question.Way switch
    {
        DoingWay.Collage => MessageText.Format(DoingMessage.CollageSent),
        DoingWay.FilmStrip => TellOfFilmStrip(question),
        _ => MessageText.Format(DoingMessage.OneByOneSent)
    };

    /// <summary>What a film strip is, with how many photos are really on it and which are its first and last.</summary>
    private static string TellOfFilmStrip(DoingQuestion question)
    {
        var apart = question.IsEveryHalfSecond ? DoingMessage.HalfASecondApart : DoingMessage.AMomentApart;
        var strip = new FilmStripSentHoles(question.Photos.Count, MessageText.Format(apart),
            question.Photos[0].Number, question.Photos[^1].Number);
        return MessageText.Format(DoingMessage.FilmStripSent, strip);
    }

    /// <summary>The small photos in the way they are sent, each picture after its words.</summary>
    private static IEnumerable<AIContent> ShowSmall(DoingQuestion question) => question.Way switch
    {
        DoingWay.Collage => ShowCollage(question),
        DoingWay.FilmStrip => Show(question.Small[0])
            .Prepend(new TextContent(MessageText.Format(DoingMessage.FilmStripFollows))),
        _ => ShowOneByOne(question)
    };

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

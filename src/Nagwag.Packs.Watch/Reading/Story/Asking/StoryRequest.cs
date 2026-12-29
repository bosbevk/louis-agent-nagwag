using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.Messages.Reader;
using Nagwag.Packs.Watch.Messages.Story;
using Nagwag.Packs.Watch.Messages.Story.Holes;

namespace Nagwag.Packs.Watch.Reading.Story.Asking;

/// <summary>
/// What we send a model for the short form: our own words, the story and the lists each in a frame, and the pictures
/// after their number and time. It has no tools.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
internal static class StoryRequest
{
    /// <summary>What a frame says its words came from.</summary>
    private const string Source = "earlier_looks";

    /// <summary>The request for this question.</summary>
    /// <param name="question">What goes along.</param>
    /// <param name="limits">How long the answer may be.</param>
    /// <param name="scale">How the model counts places in the newest picture; none asks for none.</param>
    public static ReadingRequest Build(StoryQuestion question, StoryLimits limits, PlaceScale? scale)
    {
        var (hasPeople, hasOthers) = (question.People.Count > 0, question.Others.Count > 0);
        List<string> system = [MessageText.Format(StoryMessage.Form)];
        if (hasPeople || hasOthers) system.Add(MessageText.Format(StoryMessage.Match));
        if (scale is not null) system.Add(MessageText.Format(StoryMessage.Box, new BoxHoles(scale.TellCounting())));

        List<AIContent> user = [];
        if (question.StorySoFar.Length > 0) user.AddRange(Show(StoryMessage.StoryFollows, question.StorySoFar));
        if (hasPeople || hasOthers) user.AddRange(Show(StoryMessage.ListFollows, ListOf(question)));
        user.AddRange(question.Pictures.SelectMany(ShowPicture));
        user.Add(new TextContent(MessageText.Format(StoryMessage.Question)));

        var options = new ChatOptions
        {
            MaxOutputTokens = limits.AnswerTokens,
            ResponseFormat = StoryForm.FormatFor(hasPeople, hasOthers, scale is not null),
            Reasoning = new ReasoningOptions { Effort = question.Effort }
        };
        return new ReadingRequest([
            new ChatMessage(ChatRole.System, string.Join("\n\n", system)), new ChatMessage(ChatRole.User, user)
        ], options);
    }

    /// <summary>One picture after its number and time, with a note on a strip under it.</summary>
    private static IEnumerable<AIContent> ShowPicture(StoryPicture picture, int index)
    {
        var label = new PictureAtHoles(index + 1, picture.Time);
        return ReadingRequest.ShowWithItsNote(picture.Picture, ReaderMessage.StripNote)
            .Prepend(new TextContent(MessageText.Format(StoryMessage.PictureAt, label)));
    }

    /// <summary>What these words are, and the words in a frame of their own.</summary>
    private static IEnumerable<AIContent> Show(StoryMessage what, string words)
    {
        yield return new TextContent(MessageText.Format(what));
        var source = new OutsideSource(OutsideSourceKind.ToolResult, Source);
        yield return new TextContent(new OutsideText(source, words).Framed());
    }

    /// <summary>Both lists, each under its own heading, since each has numbers of its own.</summary>
    private static string ListOf(StoryQuestion question)
    {
        List<string> lines = [];
        if (question.People.Count > 0) lines.Add(MessageText.Format(StoryMessage.People));
        lines.AddRange(question.People.Select(person => person.Tell()));
        if (question.Others.Count > 0) lines.Add(MessageText.Format(StoryMessage.Others));
        lines.AddRange(question.Others.Select(other => other.Tell()));
        return string.Join('\n', lines);
    }
}

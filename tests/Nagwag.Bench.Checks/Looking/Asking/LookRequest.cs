using System.ComponentModel;
using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.AI;
using Nagwag.Bench.Checks.Looking.Cases;
using Nagwag.Bench.Checks.Messages.Holes.Looking;
using Nagwag.Bench.Checks.Messages.Looking;

namespace Nagwag.Bench.Checks.Looking.Asking;

/// <summary>What a model is sent for one call. The words are the same for every model.</summary>
/// <param name="Messages">Our words, the framed outside words and the photos.</param>
/// <param name="Options">The form to answer in and the most the answer may take.</param>
public sealed record LookRequest(IReadOnlyList<ChatMessage> Messages, ChatOptions Options)
{
    /// <summary>What the frames say their words came from.</summary>
    private const string LooksSource = "earlier_pictures", StorySource = "story_of_the_place";

    /// <summary>How long, in seconds, a photo's place in time is written.</summary>
    private const string Seconds = "0.##";

    /// <summary>The request for this call.</summary>
    public static LookRequest Build(PlannedCall call)
    {
        List<AIContent> contents =
        [
            new TextContent(MessageText.Format(LookText.LooksFollow)),
            Frame(LooksSource, call.Case.Looks)
        ];
        if (call.HasStory)
        {
            contents.Add(new TextContent(MessageText.Format(LookText.StoryFollows)));
            contents.Add(Frame(StorySource, call.Case.Story));
        }

        foreach (var (at, photo) in call.Photos.Index())
        {
            var time = photo.At.ToString(Seconds, System.Globalization.CultureInfo.InvariantCulture);
            var label = new LookPhotoHoles(at + 1, time);
            contents.Add(new TextContent(MessageText.Format(LookText.PhotoLabel, label)));
            contents.Add(new DataContent(photo.Bytes, photo.MediaType));
        }

        contents.Add(new TextContent(MessageText.Format(QuestionFor(call.Case.Kind))));
        var options = new ChatOptions
        {
            MaxOutputTokens = LookSettings.MostAnswerTokens,
            ResponseFormat = LookAnswer.Format
        };
        return new LookRequest([
            new ChatMessage(ChatRole.System, MessageText.Format(LookText.Instructions)),
            new ChatMessage(ChatRole.User, contents)
        ], options);
    }

    /// <summary>These words from outside, framed as such.</summary>
    private static TextContent Frame(string from, string words)
    {
        var source = new OutsideSource(OutsideSourceKind.ToolResult, from);
        return new TextContent(new OutsideText(source, words).Framed());
    }

    /// <summary>The question of this kind of case.</summary>
    private static LookText QuestionFor(LookKind kind) => kind switch
    {
        LookKind.Same => LookText.SameQuestion,
        LookKind.Count => LookText.CountQuestion,
        LookKind.Doing => LookText.DoingQuestion,
        _ => throw new InvalidEnumArgumentException(nameof(kind), (int)kind, typeof(LookKind))
    };
}

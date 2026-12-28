using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.AwakeTool.Holes;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading.Asking;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;

/// <summary>
/// What the AI hears of a question it had about its photo. What the form holds as a choice is told in our words, and
/// what the reader wrote itself only inside a frame.
/// </summary>
internal static class AnswerWords
{
    /// <summary>What the reader answered.</summary>
    /// <param name="answer">The form it filled in.</param>
    /// <param name="words">What frames its own words, under the tool's name.</param>
    public static string Tell(PictureAnswer answer, PhotoWords words)
    {
        var answered = new AnsweredHoles(TellJudged(answer), words.Frame(answer.Answer));
        return MessageText.Format(AwakeToolMessage.Answered, answered);
    }

    /// <summary>How sure the reader says it is, in our words.</summary>
    public static string TellJudged(PictureAnswer answer) => MessageText.Format(MessageOf(answer));

    /// <summary>How many looks are left, or that none is.</summary>
    public static string TellLeft(AskingRoom asking)
    {
        if (!asking.HasLook) return MessageText.Format(AwakeToolMessage.LastLook);

        var left = new LooksLeftHoles(asking.Looks);
        return MessageText.Format(AwakeToolMessage.LooksLeft, left);
    }

    /// <summary>How the reader's own choices are said. One that can't tell is never said to be sure.</summary>
    private static AwakeToolMessage MessageOf(PictureAnswer answer) => answer switch
    {
        { CanTell: false } => AwakeToolMessage.AnswerUnknown,
        { Sure: Sureness.Sure } => AwakeToolMessage.AnswerSure,
        { Sure: Sureness.FairlySure } => AwakeToolMessage.AnswerFairlySure,
        _ => AwakeToolMessage.AnswerNotSure
    };
}

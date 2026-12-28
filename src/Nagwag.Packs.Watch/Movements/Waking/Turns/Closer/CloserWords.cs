using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Messages.AwakeTool;
using Nagwag.Packs.Watch.Messages.AwakeTool.Holes;
using Nagwag.Packs.Watch.Messages.CloserTool;
using Nagwag.Packs.Watch.Messages.CloserTool.Holes;
using Nagwag.Packs.Watch.Movements.Waking.Turns.Looks;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Reading.Asking;
using Nagwag.Packs.Watch.Reading.Form;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns.Closer;

/// <summary>
/// What the AI hears of closer looks. A label is our own, so it stands in plain words, and what the other model wrote
/// only inside a frame.
/// </summary>
internal static class CloserWords
{
    /// <summary>The line that names what can be looked at closer; none when nothing is marked.</summary>
    public static IReadOnlyList<string> TellPlaces(LabelledMarks? marks)
    {
        if (marks is not { All.Count: > 0 }) return [];

        var labels = new LabelsHoles(marks.TellLabels());
        return [MessageText.Format(AwakeToolMessage.Places, labels)];
    }

    /// <summary>What the other model answered of one place.</summary>
    /// <param name="label">The place's label.</param>
    /// <param name="isLightened">Whether the cut was made lighter.</param>
    /// <param name="answer">The form the model filled in.</param>
    /// <param name="words">What frames its own words, under the tool's name.</param>
    public static string Tell(string label, bool isLightened, PictureAnswer answer, PhotoWords words)
    {
        var place = new FromTheSameHoles(label);
        var which = MessageText.Format(CloserToolMessage.FromTheSame, place);
        if (isLightened) which = $"{which} {MessageText.Format(CloserToolMessage.Lightened)}";

        var people = MessageText.Format(MessageOf(answer.People));
        var answered = new CloserAnswerHoles(which, AnswerWords.TellJudged(answer), people,
            words.Frame(answer.Answer));
        return MessageText.Format(CloserToolMessage.CloserAnswer, answered);
    }

    /// <summary>How the reader's word for the people in the cut is said.</summary>
    private static CloserToolMessage MessageOf(PeopleSeen people) => people switch
    {
        PeopleSeen.None => CloserToolMessage.SeesNobody,
        PeopleSeen.One => CloserToolMessage.SeesOne,
        PeopleSeen.MoreThanOne => CloserToolMessage.SeesMore,
        _ => CloserToolMessage.CantTellPeople
    };
}

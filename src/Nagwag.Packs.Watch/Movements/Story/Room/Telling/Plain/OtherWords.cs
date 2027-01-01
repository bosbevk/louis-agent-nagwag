using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using static Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.SightingWords;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

/// <summary>What happened with an animal, a vehicle or another thing, as a sentence of the chat.</summary>
internal static class OtherWords
{
    /// <summary>One step of theirs; in the story's own words when the chat has none for it.</summary>
    public static string Tell(RoomStep step)
    {
        if (step is not { Of: { Other: { } other } member, How: { } how }) return StepWords.Tell([step]);

        var (name, state) = (Fill(PlainMessage.OneIs, member.Name.Tell()), TellOther(how));
        return SeveralWords.Begin(step.Kind switch
        {
            StepKind.Came => Fill(step.IsUnsure ? PlainMessage.NowIThink : PlainMessage.Now,
                Fill(PlainMessage.OneIs, NameNew(member.Name, other)), state),
            StepKind.CameBack => Fill(step.IsUnsure ? PlainMessage.BackIThink : PlainMessage.Back, name,
                TellAfter(state)),
            StepKind.Left or StepKind.LostSight => Fill(PlainMessage.IsGone, name),
            StepKind.Unsure => Fill(PlainMessage.CannotTellIfStill, member.Name.Tell()),
            StepKind.Went => Fill(PlainMessage.Now, member.Name.Tell(), step.Words),
            StepKind.Does => Fill(PlainMessage.Now, name,
                DoingWords.IsParked(how.Does) ? Fill(PlainMessage.ByNow, state) : state),
            _ => StepWords.Tell([step])
        });
    }

    /// <summary>How they are, behind what is said of them already; empty when nothing is known.</summary>
    public static string TellAfter(string state)
    {
        var there = Text(PlainMessage.There);
        if (state == there) return "";

        return state.StartsWith($"{there}, ", StringComparison.Ordinal) ? state[there.Length..] : $", {state}";
    }
}

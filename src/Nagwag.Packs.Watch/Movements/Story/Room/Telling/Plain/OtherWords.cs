using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.Plain;
using Nagwag.Packs.Watch.Messages.Room;
using Nagwag.Packs.Watch.Messages.Room.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.Story.Choices;
using static Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain.SightingWords;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

/// <summary>What happened with an animal, a vehicle or another thing, as a sentence of the chat.</summary>
internal static class OtherWords
{
    /// <summary>One step of theirs; in the story's own words when the chat has none for it.</summary>
    public static string Tell(RoomStep step)
    {
        if (step is not { Of: { Other: { } other } member, How: { } how }) return StepWords.Tell([step]);

        var (name, state) = (Fill(PlainMessage.OneIs, Call(member.Name)), TellOther(how));
        return SeveralWords.Begin(step.Kind switch
        {
            StepKind.Came => Fill(step.IsUnsure ? PlainMessage.NowIThink : PlainMessage.Now,
                Fill(PlainMessage.OneIs, NameNew(member.Name, other)), state),
            StepKind.CameBack => Fill(step.IsUnsure ? PlainMessage.BackIThink : PlainMessage.Back, name,
                TellAfter(state)),
            StepKind.Left or StepKind.LostSight => Fill(PlainMessage.IsGone, name),
            StepKind.Unsure => Fill(PlainMessage.CannotTellIfStill, Call(member.Name)),
            StepKind.Went => Fill(PlainMessage.Now, Call(member.Name), step.Words),
            StepKind.Does => Fill(PlainMessage.Now, name,
                DoingWords.IsParked(how.Does) ? Fill(PlainMessage.ByNow, state) : state),
            _ => StepWords.Tell([step])
        });
    }

    /// <summary>
    /// What the person reads for a name: "the white car" for the second car of a visit, and "a car" when nothing tells
    /// it from the first. Nobody reads a number for one.
    /// </summary>
    public static string Call(MemberName name)
    {
        if (name.IsPerson) return name.Tell();
        if (name.IsLikeAnother) return AddArticle(name.InColour);

        // The only gate needs no colour, and a mere "vehicle" says too little.
        var isPlain = name.Which > 1 || name.What == OtherKind.Vehicle.Wire();
        return isPlain ? MessageText.Format(RoomMessage.TheOnly, new WordsHoles(name.InColour)) : name.Tell();
    }

    /// <summary>How they are, behind what is said of them already; empty when nothing is known.</summary>
    public static string TellAfter(string state)
    {
        var there = Text(PlainMessage.There);
        if (state == there) return "";

        return state.StartsWith($"{there}, ", StringComparison.Ordinal) ? state[there.Length..] : $", {state}";
    }
}

using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding.Unsaid.Parked;

/// <summary>
/// Takes the sentences out of an AI's words about a vehicle that drove on and isn't in the photo any more. That it came
/// was told, and that it is gone the program tells by itself, unless the AI says just that.
/// </summary>
internal static class DrivenOn
{
    /// <summary>These words without such sentences. One that names a person too, and a warning, stays.</summary>
    /// <param name="words">The AI's words.</param>
    /// <param name="look">The look they are about.</param>
    public static string TakeOut(string words, RoomLook look) =>
        HasDrivenOn(look) ? NewSentences.TakeOutVehicles(words) : words;

    private static bool HasDrivenOn(RoomLook look) =>
        !look.Reading.Others.Any(other => other.Kind is OtherKind.Vehicle) &&
        (look.Before?.Others.Any(IsOnTheMove) is true ||
         look.Untold.Any(step => step is
         {
             Kind: StepKind.Left or StepKind.LostSight, MustBeTold: true, Of.Other.Kind: OtherKind.Vehicle
         }));

    private static bool IsOnTheMove(StoryOther other) =>
        other.Kind is OtherKind.Vehicle && DoingWords.IsOnTheMove(other.Does);
}

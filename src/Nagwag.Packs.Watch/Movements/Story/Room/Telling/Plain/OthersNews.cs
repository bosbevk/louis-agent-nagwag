using Nagwag.Packs.Watch.Marks.Checking;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;

/// <summary>
/// Which steps the person has to hear of. A reader forgets a parked car in one photo and has it again in the next, so
/// of a vehicle that is only that it is there, and when it moves.
/// </summary>
internal static class OthersNews
{
    /// <summary>Whether a step of this kind has to be told.</summary>
    /// <param name="member">Whom or what it is about, as they are after it.</param>
    /// <param name="kind">What happened.</param>
    public static bool MustBeTold(RoomMember member, StepKind kind) => (member.Other?.Kind, kind) switch
    {
        (OtherKind.Vehicle, StepKind.Came) => true,
        (OtherKind.Vehicle, StepKind.Left or StepKind.LostSight) =>
            DoingWords.IsOnTheMove(member.LastDid) && !DoingWords.IsGoingAway(member.LastDid),
        (OtherKind.Vehicle, StepKind.CameBack) => DoingWords.IsOnTheMove(member.Last.Does) || WasToldAsGone(member),
        (OtherKind.Vehicle, _) => false,
        (_, StepKind.Posture or StepKind.Moved or StepKind.PickedUp or StepKind.PutDown or StepKind.Does) => false,
        _ => member.Matters
    };

    /// <summary>Whether a vehicle that stood parked is on the move now, or the other way round.</summary>
    /// <param name="member">What it is, as it was before this look.</param>
    /// <param name="now">How it is in it.</param>
    public static bool HasTurned(RoomMember member, Sighting now)
    {
        if (member is not { Other.Kind: OtherKind.Vehicle, Presence: Presence.Here }) return false;

        var wasMoving = DoingWords.IsOnTheMove(member.LastDid);
        if (wasMoving) return DoingWords.IsParked(now.Does);

        // A model says of a parked car now and then that it drives. Its place says that it does.
        var standsThere = member.Last.Area is { } then && now.Area is { } here && Overlap.AreAlike(then, here);
        return !standsThere && DoingWords.IsOnTheMove(now.Does);
    }

    /// <summary>
    /// Whether a vehicle that was on the move isn't in this photo for the reader and for the person finder. Two who
    /// miss it are enough, so it is told as gone without another look.
    /// </summary>
    public static bool HasDrivenOn(RoomMember member, StoryReading now) =>
        member is { Other.Kind: OtherKind.Vehicle, Missed: > 0 } && now.FinderHasNoVehicle &&
        DoingWords.IsOnTheMove(member.LastDid);

    /// <summary>Whether the person knows that it went, since they read that or that it was going away.</summary>
    private static bool WasToldAsGone(RoomMember member) =>
        member.Steps.LastOrDefault(step => step.Kind is StepKind.Left or StepKind.LostSight) is { } gone &&
        (gone.MustBeTold || DoingWords.IsGoingAway(gone.How?.Does ?? ""));
}

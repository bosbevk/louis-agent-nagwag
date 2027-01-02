using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Following.Beside;

/// <summary>Says who may be new since a look, and whether an AI's turn about that look may make way for them.</summary>
internal static class Newcomers
{
    /// <summary>
    /// The newest photo with somebody in it who may not have been in this look, once there is one. It never comes where
    /// no person finder looks.
    /// </summary>
    public static async Task<EyePhoto> WaitAsync(StoryLook story, FollowedLook since, CancellationToken stop)
    {
        if (story.Judge is { } judge && since.Seen.Seen is { } photo)
            return await judge.WaitForSomebodyNewAsync(photo, since.InRoom.People.Count, stop);

        await Task.Delay(Timeout.InfiniteTimeSpan, stop);
        throw new OperationCanceledException(stop);
    }

    /// <summary>Whether there is such a photo by now.</summary>
    public static bool HasOne(StoryLook story, FollowedLook since) => since.Seen.Seen is { } photo &&
        story.Judge?.SeesSomebodyNewSince(photo, since.InRoom.People.Count) is true;

    /// <summary>
    /// Whether all that is new in it is that somebody went, whom nobody sees any more. The program tells that by
    /// itself, so an AI's words about it may be dropped. A warning never may.
    /// </summary>
    public static bool MayMakeWay(FollowedLook look) => look.IsEmptyToBoth && look.InRoom.Untold.All(step =>
        step.Kind is StepKind.Left or StepKind.LostSight or StepKind.AllGone or StepKind.Went);
}

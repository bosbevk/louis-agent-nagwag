using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

/// <summary>
/// What one of a visit is in its scene. Every place without a box is a guess, as the Looking agent gave it.
/// </summary>
internal static class MemberEntries
{
    /// <summary>A person of the visit.</summary>
    /// <param name="id">Their id.</param>
    /// <param name="member">What is known of them.</param>
    /// <param name="countedAt">When the photo was taken a verdict counted; none where there is no verdict.</param>
    /// <param name="background">The drawing of the place.</param>
    public static ScenePerson PersonOf(SceneId id, RoomMember member, DateTimeOffset? countedAt,
        SceneBackground background)
    {
        var seen = SeenOf(member);
        if (seen.Presence is ScenePresence.Here && !IsSeen(member, countedAt))
            seen = seen with { Presence = ScenePresence.MayBeHidden };
        var person = new ScenePerson(id, SceneCertainty.Sure, seen, ScenePlace.GuessOf(member.Last.Spot))
        {
            Word = SettingChoice.TryParse(member.Name.What, out PersonWord? word) && word is { } known
                ? known
                : PersonWord.Person
        };
        return Describe(person, member.Last, background);
    }

    /// <summary>Whether a person is in the newest photo, as far as is known.</summary>
    public static bool IsSeen(RoomMember member, DateTimeOffset? countedAt) =>
        member is { Presence: Presence.Here, Missed: 0 } && (countedAt is null || member.LastSeenAt == countedAt);

    /// <summary>One who was counted and not pointed out, of whom nothing else is known.</summary>
    public static ScenePerson UnlistedOf(SceneId id, SceneCertainty certainty, SceneSeen seen) =>
        new(id, certainty, seen, ScenePlace.GuessOf(StorySpot.CannotTell));

    /// <summary>The same person with how they were seen.</summary>
    public static ScenePerson Describe(ScenePerson person, Sighting seen, SceneBackground background) => person with
    {
        Place = ScenePlace.PlaceOf(seen, background),
        Looks = seen.Looks,
        Details = seen.Details,
        Posture = seen.Posture,
        Does = seen.Does,
        Hands = HandsOf(seen)
    };

    /// <summary>The same person in this box.</summary>
    public static ScenePerson Place(ScenePerson person, ViewArea box, SceneBackground background) =>
        person with { Place = ScenePlace.PlaceOf(box, background) };

    /// <summary>An animal of the visit.</summary>
    public static SceneAnimal AnimalOf(SceneId id, RoomMember member) =>
        new(id, SceneCertainty.Sure, SeenOf(member), ScenePlace.GuessOf(member.Last.Spot))
        {
            Name = member.Name.What,
            Colour = member.Other!.Colour,
            Does = member.Last.Does
        };

    /// <summary>A thing or a vehicle of the visit.</summary>
    public static SceneThing ThingOf(SceneId id, RoomMember member) =>
        new(id, member.IsMaybe ? SceneCertainty.Maybe : SceneCertainty.Sure, SeenOf(member),
            ScenePlace.GuessOf(member.Last.Spot))
        {
            Name = member.Name.What,
            Colour = member.Other!.Colour
        };

    private static SceneSeen SeenOf(RoomMember member)
    {
        var presence = member switch
        {
            { Presence: Presence.Here, Missed: 0 } => ScenePresence.Here,
            { Presence: Presence.SeenLeaving } => ScenePresence.SeenLeaving,
            { IsToldAsGone: true } => ScenePresence.Gone,
            _ => ScenePresence.MayBeHidden
        };
        return new SceneSeen(member.Since, member.LastSeenAt, presence) { Way = member.WayOut };
    }

    /// <summary>What an earlier look saw in the hands is no word of what is in them now.</summary>
    private static SceneHands HandsOf(Sighting last) => last switch
    {
        { Holds: null } or { HoldsAsBefore: true } => SceneHands.NotSeen,
        { Holds.Length: 0 } => SceneHands.Empty,
        _ => new SceneHands(AreSeen: true, last.Holds)
    };
}

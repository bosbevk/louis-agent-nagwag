using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds.Placing;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

/// <summary>What one of a visit is in its scene. Every place is a guess, as the Looking agent gave it.</summary>
internal static class MemberEntries
{
    /// <summary>A person of the visit.</summary>
    public static ScenePerson PersonOf(SceneId id, RoomMember member) =>
        new(id, SceneCertainty.Sure, SeenOf(member), ScenePlace.GuessOf(member.Last.Spot))
        {
            Word = SettingChoice.TryParse(member.Name.What, out PersonWord? word) && word is { } known
                ? known
                : PersonWord.Person,
            Looks = member.Last.Looks,
            Details = member.Last.Details,
            Posture = member.Last.Posture,
            Does = member.Last.Does,
            Hands = HandsOf(member.Last)
        };

    /// <summary>One more person than the Looking agent could point out, of whom nothing else is known.</summary>
    public static ScenePerson MaybeOf(SceneId id, DateTimeOffset since, DateTimeOffset lastSeen) =>
        new(id, SceneCertainty.Maybe, new SceneSeen(since, lastSeen, ScenePresence.Here),
            ScenePlace.GuessOf(StorySpot.CannotTell));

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
        new(id, SceneCertainty.Sure, SeenOf(member), ScenePlace.GuessOf(member.Last.Spot))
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
            _ => ScenePresence.MayBeHidden
        };
        return new SceneSeen(member.Since, member.LastSeenAt, presence);
    }

    /// <summary>What an earlier look saw in the hands is no word of what is in them now.</summary>
    private static SceneHands HandsOf(Sighting last) => last switch
    {
        { Holds: null } or { HoldsAsBefore: true } => SceneHands.NotSeen,
        { Holds.Length: 0 } => SceneHands.Empty,
        _ => new SceneHands(AreSeen: true, last.Holds)
    };
}

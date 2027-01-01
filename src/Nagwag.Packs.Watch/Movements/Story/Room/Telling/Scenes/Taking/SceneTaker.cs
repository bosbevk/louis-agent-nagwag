using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

/// <summary>
/// Makes the scene of one visit from what is known of it. Whoever got an id keeps it for as long as the visit knows
/// them.
/// </summary>
internal sealed class SceneTaker
{
    /// <summary>
    /// The most people who were counted and not pointed out that get an id. One look can count a whole crowd.
    /// </summary>
    private const int MostMaybes = 3;

    private readonly SceneIds _ids = new();
    private readonly Dictionary<RoomMember, SceneId> _known = [];
    private readonly List<(SceneId Id, DateTimeOffset Since)> _maybes = [];

    /// <summary>The scene as it is known now.</summary>
    /// <param name="last">The newest look; none before the first.</param>
    /// <param name="members">Everybody and everything of the visit.</param>
    /// <param name="untold">What the person wasn't told of, the oldest first.</param>
    /// <param name="now">The time, in UTC.</param>
    /// <param name="background">The drawing of the place.</param>
    public TakenScene Take(RoomLook? last, IReadOnlyList<RoomMember> members, IReadOnlyList<RoomStep> untold,
        DateTimeOffset now, SceneBackground background)
    {
        NoteIds(members);
        NoteMaybes(last, members);

        // A step that only says again what was just said is neither news nor worth its room. That a parked vehicle was
        // first seen is no news either, and says how it stands.
        List<RoomStep> news = [.. untold.Where(step => !step.IsRepeat)];
        var happened = members.SelectMany(member => member.Steps
                .Where(step => !step.IsRepeat || step.Kind is StepKind.Came)
                .SelectMany(step => StepHappenings.HappeningsOf(step, _known[member])))
            .Concat(news.Where(step => FindMember(step, members) is null)
                .SelectMany(step => StepHappenings.HappeningsOf(step, FindMaybe(step))));

        var scene = new Scene(now, background)
        {
            HasLooked = last is not null,
            IsCounted = last is null or { Reading: { Count: not null, MayBeMore: false } },
            People =
            [
                .. members.Where(one => one.Other is null).Select(one => MemberEntries.PersonOf(_known[one], one)),
                .. _maybes.Select(one => MemberEntries.MaybeOf(one.Id, one.Since, last!.At))
            ],
            Animals =
            [
                .. members.Where(one => one.Other is { IsAnimal: true })
                    .Select(one => MemberEntries.AnimalOf(_known[one], one))
            ],
            Things =
            [
                .. members.Where(one => one.Other is { IsAnimal: false })
                    .Select(one => MemberEntries.ThingOf(_known[one], one))
            ],
            Happened = [.. happened.OrderBy(one => one.At)],
            KnowsWays = false,
            News = [.. news.Select(step => NewsOf(step, members)).Distinct()],
            Doubted = members.Where(one => one.IsUnsure).Select(one => _known[one]).ToHashSet(),
            CannotSee = last is { Reading: { WritingToYou: false } reading } ? reading.CannotSee : ""
        };
        return new TakenScene(scene, MakeNames(members));
    }

    /// <summary>Gives an id to whoever has none, and forgets those the visit forgot.</summary>
    private void NoteIds(IReadOnlyList<RoomMember> members)
    {
        foreach (var gone in _known.Keys.Except(members).ToList()) _known.Remove(gone);
        foreach (var member in members)
        {
            if (!_known.ContainsKey(member)) _known.Add(member, _ids.Take(KindOf(member.Other)));
        }
    }

    /// <summary>As many maybes as the newest look counted people beyond those it could point out.</summary>
    private void NoteMaybes(RoomLook? last, IReadOnlyList<RoomMember> members)
    {
        var seen = members.Count(one => one is { Other: null, Presence: Presence.Here, Missed: 0 });
        var more = last is null ? 0 : Math.Clamp(last.Reading.MostPeople - seen, 0, MostMaybes);
        while (_maybes.Count > more) _maybes.RemoveAt(_maybes.Count - 1);
        while (_maybes.Count < more) _maybes.Add((_ids.Take(SceneIdKind.Person), last!.At));
    }

    private static SceneIdKind KindOf(StoryOther? other) => other switch
    {
        null => SceneIdKind.Person,
        { IsAnimal: true } => SceneIdKind.Animal,
        { Kind: OtherKind.Vehicle } => SceneIdKind.Vehicle,
        _ => SceneIdKind.Thing
    };

    private SceneNews NewsOf(RoomStep step, IReadOnlyList<RoomMember> members)
    {
        var who = FindMember(step, members) is { } member ? _known[member] : FindMaybe(step);
        return new SceneNews(step.At, who)
        {
            What = who is null ? StepHappenings.HappeningsOf(step, who)[0] : null
        };
    }

    /// <summary>Whom a step is about; none when that is nobody, or one the visit forgot.</summary>
    private static RoomMember? FindMember(RoomStep step, IReadOnlyList<RoomMember> members) => step.Who.Length == 0
        ? null
        : members.FirstOrDefault(member => member.Steps.Any(theirs => ReferenceEquals(theirs, step))) ??
          members.FirstOrDefault(member => member.Name.Tell() == step.Who);

    /// <summary>That more people were counted is about the first of the maybes.</summary>
    private SceneId? FindMaybe(RoomStep step) =>
        step.Kind is StepKind.MorePeople && _maybes.Count > 0 ? _maybes[0].Id : null;

    private SceneNames MakeNames(IReadOnlyList<RoomMember> members)
    {
        var maybe = MessageText.Format(SceneMessage.MaybeAPerson);
        return new SceneNames(
        [
            .. members.Select(one => new SceneName(_known[one].Tell(), one.Name.Tell(), one.Name.IsTheirsAlone)),
            .. _maybes.Select(one => new SceneName(one.Id.Tell(), maybe, IsTheirsAlone: false))
        ]);
    }
}

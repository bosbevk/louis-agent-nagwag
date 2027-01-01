using Nagwag.Packs.Watch.Movements.Story.Room.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Plain;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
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
    private readonly SceneIds _ids = new();
    private readonly Dictionary<RoomMember, SceneId> _known = [];
    private readonly UnlistedPeople _unlisted = new();

    /// <summary>The scene as it is known now.</summary>
    /// <param name="last">The newest look; none before the first.</param>
    /// <param name="members">Everybody and everything of the visit.</param>
    /// <param name="untold">What the person wasn't told of, the oldest first.</param>
    /// <param name="now">The time, in UTC.</param>
    /// <param name="background">The drawing of the place.</param>
    /// <param name="ways">The way each of them went, as far as anything follows that.</param>
    public TakenScene Take(RoomLook? last, IReadOnlyList<RoomMember> members, IReadOnlyList<RoomStep> untold,
        DateTimeOffset now, SceneBackground background, IReadOnlyDictionary<RoomMember, IReadOnlyList<SeenPoint>> ways)
    {
        NoteIds(members);
        // A verdict says how many are sure in the newest photo itself, so whoever isn't in it may only be hidden.
        var countedAt = last?.Counted is null ? (DateTimeOffset?)null : last.At;
        // Of a crowd only those the person is warned of stand in the scene by themselves.
        var isOfAll = last is { IsOfAll: true };
        List<RoomMember> listed = isOfAll ? [.. members.Where(IsWarnedOfOrNoPerson)] : [.. members];
        var seen = members.Count(one => one.Other is null && MemberEntries.IsSeen(one, countedAt));
        _unlisted.Note(isOfAll ? null : last, seen, _ids);

        // A step that only says again what was just said is neither news nor worth its room. That a parked vehicle was
        // first seen is no news either, and says how it stands.
        List<RoomStep> news = [.. untold.Where(step => !step.IsRepeat)];
        var happened = listed.SelectMany(member => member.Steps
                .Where(step => !step.IsRepeat || step.Kind is StepKind.Came)
                .SelectMany(step => StepHappenings.HappeningsOf(step, _known[member])))
            .Concat(news.Where(step => FindMember(step, members) is null)
                .SelectMany(step => StepHappenings.HappeningsOf(step, FindMaybe(step))));

        var scene = new Scene(now, background)
        {
            HasLooked = last is not null,
            IsCounted = last is null or { Reading: { Count: not null, MayBeMore: false } },
            About = last?.CrowdOf,
            People =
            [
                .. listed.Where(one => one.Other is null)
                    .Select(one => MemberEntries.PersonOf(_known[one], one, countedAt, background)),
                .. _unlisted.List(background)
            ],
            SureWithoutId = _unlisted.SureWithoutId,
            MaybesWithoutId = _unlisted.MaybesWithoutId,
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
            Moved = [.. listed.Where(ways.ContainsKey).Select(one => new SceneMove(_known[one], ways[one]))],
            KnowsWays = false,
            // What is handed over as new gets told, so a fence that only stands there isn't.
            News =
            [
                .. news.Where(step => FindMember(step, members)?.Other is not { Kind: OtherKind.Thing } thing ||
                        StandingBook.IsNews(last?.Turned ?? [], thing.Name, step.Words, step.At))
                    .Select(step => NewsOf(step, members)).Distinct()
            ],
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

    private static bool IsWarnedOfOrNoPerson(RoomMember one) =>
        one.Other is not null || one.Steps.Any(step => step.IsWarning);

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

    /// <summary>That more people were counted is about the first of those nobody pointed out.</summary>
    private SceneId? FindMaybe(RoomStep step) => step.Kind is StepKind.MorePeople ? _unlisted.FirstId : null;

    private SceneNames MakeNames(IReadOnlyList<RoomMember> members) => new(
    [
        .. members.Select(one => new SceneName(_known[one].Tell(), OtherWords.Call(one.Name),
            one.Name is { IsTheirsAlone: true, IsLikeAnother: false })),
        .. _unlisted.ListNames()
    ]);
}

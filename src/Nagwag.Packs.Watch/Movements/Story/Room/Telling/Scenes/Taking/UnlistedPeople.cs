using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Naming;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;

/// <summary>
/// The people the newest look counted and the visit knows nobody for: sure ones nobody described, and those who only
/// may be there. Each keeps their id for as long as as many are counted.
/// </summary>
internal sealed class UnlistedPeople
{
    /// <summary>The most of them that get an id. One look can count a whole crowd.</summary>
    private const int Most = 3;

    private readonly List<(SceneId Id, DateTimeOffset Since)> _all = [];
    private RoomLook? _last;
    private int _sure;
    private int _maybe;

    /// <summary>The id of the first one; none when there are none.</summary>
    public SceneId? FirstId => _all.Count > 0 ? _all[0].Id : null;

    /// <summary>How many sure ones have no id.</summary>
    public int SureWithoutId => Math.Max(0, _sure - Most);

    /// <summary>How many maybes have none, where a verdict counted them.</summary>
    public int MaybesWithoutId => _last?.Counted is null ? 0 : _maybe - (_all.Count - Math.Min(_sure, Most));

    /// <summary>Takes in the newest look.</summary>
    /// <param name="last">The look; none before the first.</param>
    /// <param name="known">How many people of the visit are in it.</param>
    /// <param name="ids">Gives the ids.</param>
    public void Note(RoomLook? last, int known, SceneIds ids)
    {
        _last = last;
        (_sure, _maybe) = last switch
        {
            null => (0, 0),
            { Counted: { } counted } => (Math.Max(0, counted.Sure - known), counted.Maybes),
            _ => (0, Math.Max(0, last.Reading.MostPeople - known))
        };
        var count = Math.Min(_sure + _maybe, Most);
        if (_all.Count > count) _all.RemoveRange(count, _all.Count - count);
        while (_all.Count < count) _all.Add((ids.Take(SceneIdKind.Person), last!.At));
    }

    /// <summary>What each of them is in the scene, the sure ones first.</summary>
    public IEnumerable<ScenePerson> List(SceneBackground background) => _all.Select((one, index) =>
    {
        var seen = new SceneSeen(one.Since, _last!.At, ScenePresence.Here);
        if (index < _sure) return MemberEntries.UnlistedOf(one.Id, SceneCertainty.Sure, seen);

        var (at, counted) = (index - _sure, _last.Counted);
        var maybe = MemberEntries.UnlistedOf(one.Id, SceneCertainty.Maybe, seen);
        if (counted is null) return maybe;
        if (at < counted.Others.Count) return MemberEntries.Describe(maybe, counted.Others[at], background);

        var box = at - counted.Others.Count;
        return box < counted.Undescribed.Count
            ? MemberEntries.Place(maybe, counted.Undescribed[box], background)
            : maybe;
    });

    /// <summary>What the person calls each of them.</summary>
    public IEnumerable<SceneName> ListNames() => _all.Select((one, index) =>
    {
        var name = index < _sure ? SceneMessage.Somebody : SceneMessage.MaybeAPerson;
        return new SceneName(one.Id.Tell(), MessageText.Format(name), IsTheirsAlone: false);
    });
}

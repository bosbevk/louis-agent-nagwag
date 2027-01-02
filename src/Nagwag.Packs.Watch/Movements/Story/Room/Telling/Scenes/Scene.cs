using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;

/// <summary>
/// What an agent gets in place of a photo: the place, who and what is there, how they moved, what happened, and what
/// isn't known. It has no room for a photo, a path to one, a traced outline or anybody's origin.
/// </summary>
/// <param name="Now">The time it is told at, in UTC.</param>
/// <param name="Background">The drawing of the place, or a blank one.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record Scene(DateTimeOffset Now, SceneBackground Background)
{
    /// <summary>What the place is called; blank when nobody named it.</summary>
    public string Place { get; init; } = "";

    /// <summary>The light, as the Looking agent reads it.</summary>
    public SceneLight Light { get; init; }

    /// <summary>When the watching started, while that still matters; none after that.</summary>
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>Whether any photo was read yet. Without one, nobody seen says nothing.</summary>
    public bool HasLooked { get; init; } = true;

    /// <summary>
    /// Whether the newest look could count the people. When it couldn't, those it doesn't show may still be there.
    /// </summary>
    public bool IsCounted { get; init; } = true;

    /// <summary>About how many people there are when none of them is told of by themselves; none else.</summary>
    public int? About { get; init; }

    /// <summary>The people, and what may be one.</summary>
    public IReadOnlyList<ScenePerson> People { get; init; } = [];

    /// <summary>How many more people are sure and stand in no list, since a crowd gets no ids.</summary>
    public int SureWithoutId { get; init; }

    /// <summary>How many more people there may be, likewise.</summary>
    public int MaybesWithoutId { get; init; }

    /// <summary>The animals.</summary>
    public IReadOnlyList<SceneAnimal> Animals { get; init; } = [];

    /// <summary>The things and vehicles.</summary>
    public IReadOnlyList<SceneThing> Things { get; init; } = [];

    /// <summary>What happened, the oldest first.</summary>
    public IReadOnlyList<SceneHappening> Happened { get; init; } = [];

    /// <summary>The way each of them went.</summary>
    public IReadOnlyList<SceneMove> Moved { get; init; } = [];

    /// <summary>Whether anything follows the ways. When nothing does, no way says nothing of who moved.</summary>
    public bool KnowsWays { get; init; } = true;

    /// <summary>Who may be another one than before.</summary>
    public IReadOnlySet<SceneId> Doubted { get; init; } = new HashSet<SceneId>();

    /// <summary>What the person wasn't told of yet, the oldest first.</summary>
    public IReadOnlyList<SceneNews> News { get; init; } = [];

    /// <summary>What the Looking agent says the camera can't see; empty when it says nothing of that.</summary>
    public string CannotSee { get; init; } = "";

    /// <summary>Who is there and had no room for more than their id.</summary>
    public IReadOnlyList<ISceneEntry> LeftOut { get; init; } = [];

    /// <summary>The scene when the program starts: no photo was read, so nothing is known.</summary>
    public static Scene StartOf(DateTimeOffset now, SceneBackground background, string place) => new(now, background)
    {
        Place = place,
        StartedAt = now,
        HasLooked = false
    };

    /// <summary>
    /// The same for an agent that is woken to tell what is new. It leaves out whoever the person knows to be gone, but
    /// for one who seems to hold something, and says nothing of hands that couldn't be seen.
    /// </summary>
    public Scene KeepNews()
    {
        var needed = News.Select(one => one.Who).Concat(Things.Select(one => one.HeldBy)).ToHashSet();
        HashSet<SceneId?> old =
        [
            .. People.Concat<ISceneEntry>(Animals)
                .Where(one => one.Seen.Presence is ScenePresence.Gone && !needed.Contains(one.Id)).Select(one => one.Id)
        ];
        return this with
        {
            People =
            [
                .. People.Where(one => !old.Contains(one.Id))
                    .Select(one => one.Hands is { AreSeen: false } ? one with { Hands = null } : one)
            ],
            Animals = [.. Animals.Where(one => !old.Contains(one.Id))],
            Happened = [.. Happened.Where(one => !old.Contains(one.Who))],
            Moved = [.. Moved.Where(one => !old.Contains(one.Id))]
        };
    }
}

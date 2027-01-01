using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Reading.Doing;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Adding;

/// <summary>
/// What a visit has to bear out that a gate, a door or a fence stands open, shut, broken or moved. That the form has it
/// as changed is no proof, since a small model writes "gate open" there of a closed gate, photo after photo.
/// </summary>
/// <param name="look">The newest look.</param>
/// <param name="scene">The scene of the visit; none when nobody was woken with one.</param>
/// <param name="action">What the last photos said somebody did; none when nobody read them.</param>
internal sealed class StandingProof(RoomLook look, Scene? scene, DoingReading? action)
{
    /// <summary>What one does to a gate, after which it may stand in any way.</summary>
    private static readonly HashSet<string> Acts =
    [
        .. """
            opens opening closes closing shuts shutting locks locking unlocks unlocking forces forcing breaks breaking
            kicks kicking pushes pushing pulls pulling lifts lifting moves moving smashes smashing cuts cutting rams
            ramming slides sliding hits hitting
            """.Split([' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
    ];

    /// <summary>
    /// Whether it may be told: somebody was seen at work on the thing, or it turned since the person was last told.
    /// That it is broken or moved also counts when the Looking agent says it of the thing itself, and nothing else.
    /// </summary>
    /// <param name="thing">What it is, such as "gate".</param>
    /// <param name="state">How it stands, such as "open".</param>
    public bool Holds(string thing, string state)
    {
        if (ListDone().Any(done => IsWorkOn(done, thing))) return true;

        var said = StandingWays.ListIn(state).First();
        if (said.IsOpenOrShut()) return HasTurned(thing, said);

        var things = look.Reading.Others.Where(other => Names(other.Name, thing));
        var now = things.SelectMany(other => StandingWays.ListIn(other.Does));
        return now.Contains(said) && StatesBefore(thing).All(before => before == said);
    }

    /// <summary>Whether it was last read to turn this way, in a look the person wasn't told of yet.</summary>
    private bool HasTurned(string thing, Standing said)
    {
        var since = look.Untold.Select(step => step.At).Append(look.At).Min();
        return look.Turned.LastOrDefault(turn => Names(turn.Name, thing)) is { } last &&
               last.Now == said && last.At >= since;
    }

    /// <summary>What people were seen to do, in the looks and in the photos between them.</summary>
    private IEnumerable<string> ListDone() =>
    [
        .. look.Reading.Persons.Select(person => person.Does),
        .. (scene?.Happened ?? []).Where(one => one.Who is { Kind: SceneIdKind.Person }).Select(one => one.Words),
        .. (action?.Steps ?? []).Select(step => $"{step.Kind.Wire()} {step.What}"),
        action?.Now ?? ""
    ];

    /// <summary>
    /// Whether this is work on that thing, or on something it doesn't name. Who "stands by open gate" does none.
    /// </summary>
    private static bool IsWorkOn(string done, string thing)
    {
        var words = WordsOf(done);
        var at = Array.FindIndex(words, Acts.Contains);
        // A form's answer begins with its verb, now and then in the plain form: "open gate".
        if (at < 0 && words is [var first, ..] && Acts.Contains($"{first}s")) at = 0;
        return at >= 0 && (at == words.Length - 1 || words.Skip(at).Any(word => Names(word, thing)));
    }

    /// <summary>How such a thing was seen to stand earlier in the visit.</summary>
    private IEnumerable<Standing> StatesBefore(string thing)
    {
        if (scene is null) return [];

        var alike = scene.Things.Where(one => Names(one.Name, thing)).Select(one => one.Id).ToHashSet();
        return scene.Happened.Where(one => one.Who is { } who && alike.Contains(who))
            .SelectMany(one => StandingWays.ListIn(one.Words));
    }

    /// <summary>The words by themselves, in small letters.</summary>
    private static string[] WordsOf(string words) =>
        words.ToLowerInvariant().Split([' ', ',', '.', ';', ':'], StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Whether this name is one of that thing: "metal gate" is one of "gate".</summary>
    private static bool Names(string name, string thing) => ComparedWords.ShareOne(name, thing);
}

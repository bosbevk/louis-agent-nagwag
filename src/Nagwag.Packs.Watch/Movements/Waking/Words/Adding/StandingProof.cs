using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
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

    /// <summary>The words that say the same of how a thing stands.</summary>
    private static readonly string[][] Alike =
    [
        ["open", "opened", "ajar", "unlocked", "unlatched"], ["closed", "shut", "locked", "latched"],
        ["broken", "damaged", "bent", "smashed"], ["moved", "displaced"]
    ];

    /// <summary>
    /// Whether it may be told: somebody was seen at work on the thing, or the Looking agent says it of the thing itself
    /// and said nothing else of it in this visit.
    /// </summary>
    /// <param name="thing">What it is, such as "gate".</param>
    /// <param name="state">How it stands, such as "open".</param>
    public bool Holds(string thing, string state)
    {
        if (ListDone().Any(done => IsWorkOn(done, thing))) return true;

        var said = GroupOf(state);
        var things = look.Reading.Others.Where(other => Names(other.Name, thing));
        var now = things.SelectMany(other => StatesIn(other.Does));
        return now.Contains(said) && StatesBefore(thing).All(before => before == said);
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
    private IEnumerable<int> StatesBefore(string thing)
    {
        if (scene is null) return [];

        var alike = scene.Things.Where(one => Names(one.Name, thing)).Select(one => one.Id).ToHashSet();
        return scene.Happened.Where(one => one.Who is { } who && alike.Contains(who))
            .SelectMany(one => StatesIn(one.Words));
    }

    /// <summary>The ways of standing that these words name, each as its place among the groups.</summary>
    private static IEnumerable<int> StatesIn(string words) => WordsOf(words).Select(GroupOf).Where(at => at >= 0);

    /// <summary>The group this word belongs to; below nothing when it names no way of standing.</summary>
    private static int GroupOf(string state) =>
        Array.FindIndex(Alike, one => one.Contains(state, StringComparer.OrdinalIgnoreCase));

    /// <summary>The words by themselves, in small letters.</summary>
    private static string[] WordsOf(string words) =>
        words.ToLowerInvariant().Split([' ', ',', '.', ';', ':'], StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Whether this name is one of that thing: "metal gate" is one of "gate".</summary>
    private static bool Names(string name, string thing) => ComparedWords.ShareOne(name, thing);
}

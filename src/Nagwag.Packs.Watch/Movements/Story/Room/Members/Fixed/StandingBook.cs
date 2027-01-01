using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Members.Fixed;

/// <summary>
/// Remembers how the gates, doors and other fixed things of a visit were last read to stand. That one is open is only
/// news once it was read as shut.
/// </summary>
internal sealed class StandingBook
{
    /// <summary>How many turns are remembered, the newest ones.</summary>
    private const int MostTurns = 50;

    /// <summary>How each was last read to stand, by what kind of thing it is.</summary>
    private readonly Dictionary<string, Standing> _last = [];

    private IReadOnlyList<StandingTurn> _turns = [];

    /// <summary>Everything that turned in this visit, the oldest first.</summary>
    public IReadOnlyList<StandingTurn> Turns => _turns;

    /// <summary>Takes in a look.</summary>
    /// <param name="reading">What it says.</param>
    /// <param name="at">When its picture was taken, in UTC.</param>
    public void Take(StoryReading reading, DateTimeOffset at)
    {
        var said = new HashSet<string>();
        foreach (var thing in reading.Others.Where(other => other.Kind is OtherKind.Thing))
        {
            if (FixedThings.FindKind(thing.Name) is { } kind) Note(kind, thing.Name, thing.Does);
        }

        // What is said of the thing itself counts for more than the line about what changed.
        if (FixedThings.FindKind(reading.Changed) is { } changed) Note(changed, reading.Changed, reading.Changed);

        void Note(string kind, string name, string words)
        {
            var ways = StandingWays.ListIn(words).Where(way => way.IsOpenOrShut()).ToList();
            if (ways.Count == 0 || !said.Add(kind)) return;

            var isTurned = _last.TryGetValue(kind, out var before) && before != ways[0];
            _last[kind] = ways[0];
            if (isTurned) _turns = [.. _turns.TakeLast(MostTurns - 1), new StandingTurn(at, name, ways[0])];
        }
    }

    /// <summary>
    /// Whether it is news what a look says of such a thing. That it stands or is seen there never is, and neither is
    /// that it is open or shut, unless it turned in that look.
    /// </summary>
    /// <param name="turns">What turned in the visit.</param>
    /// <param name="name">What the thing is called, or a line about it.</param>
    /// <param name="words">What is said of it.</param>
    /// <param name="at">When the picture of that look was taken.</param>
    public static bool IsNews(IReadOnlyList<StandingTurn> turns, string name, string words, DateTimeOffset at)
    {
        if (FixedThings.FindKind(name) is not { } kind) return true;
        if (!FixedThings.SayChange(words)) return false;

        var ways = StandingWays.ListIn(words).ToList();
        return ways.Count == 0 || ways.Exists(way => !way.IsOpenOrShut()) ||
               turns.Any(turn => turn.At == at && FixedThings.FindKind(turn.Name) == kind && ways.Contains(turn.Now));
    }
}

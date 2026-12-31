using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets.Lines;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

/// <summary>Puts a scene in words, again and again with less of it until it fits.</summary>
/// <param name="whole">
/// All of the scene, for how many there are, what is new and what isn't known: those never get shorter for want of
/// room.
/// </param>
/// <param name="tellTime">Writes a time as the person reads times.</param>
/// <param name="limits">How much is told.</param>
internal sealed class SheetMaker(Scene whole, Func<DateTimeOffset, string> tellTime, SceneLimits limits)
{
    /// <summary>Every way in full. Working one out goes over all its photos, so it is done once.</summary>
    private readonly IReadOnlyList<(SceneId Id, IReadOnlyList<WayLine> Lines, IReadOnlyList<SheetPoint> Points)> _ways =
    [
        .. whole.Moved.Select(move => (move.Id, Lines: new MovementWords(move.Id.Tell(), tellTime).Tell(move.Points),
            MakePoints(move, tellTime))).Where(way => way.Lines.Count > 0)
    ];

    /// <summary>The scene in words.</summary>
    /// <param name="scene">What there is room for.</param>
    /// <param name="moveLines">The most sentences of one's way.</param>
    public SceneSheet Make(Scene scene, int moveLines)
    {
        var light = whole.Light is SceneLight.CannotTell
            ? MessageText.Format(SceneMessage.NotSeen)
            : SceneWords.Fill(SceneMessage.Seems, whole.Light.Wire().Replace('_', ' '));
        var head = new HeadHoles(tellTime(whole.Now), light, CountLine.Tell(whole, limits));
        var leftOut = string.Join(", ", scene.LeftOut.Select(one => $"{one.Id.Tell()} {one.Certainty.Wire()}"));
        var going = scene.Moved.Select(move => move.Id).ToHashSet();
        List<SheetMove> moved =
        [
            .. _ways.Where(way => going.Contains(way.Id)).Select(way =>
                new SheetMove(way.Id.Tell(), ShortenLines(way.Lines, moveLines), ShortenPoints(way.Points)))
        ];
        var sentences = _ways.Sum(way => way.Lines.Count) - moved.Sum(move => move.Lines.Count);
        var doubted = _ways.Where(way => way.Lines.Any(line => line.IsDoubt)).Select(way => way.Id).ToHashSet();

        return new SceneSheet(SceneWords.Take(whole.Place, limits.WordsLetters),
            MessageText.Format(SceneMessage.Head, head), EmptyWords.Find(whole), MakeEntries(scene.People),
            MakeEntries(scene.Animals), MakeEntries(scene.Things), leftOut, [.. scene.Happened.Select(MakeHappening)],
            moved, NotToldLine.Tell(scene, whole, sentences), NewsLine.Tell(whole.News, tellTime, limits),
            UnknownLine.Tell(whole, doubted, tellTime, limits), whole.Background);
    }

    private IReadOnlyList<SheetEntry> MakeEntries(IEnumerable<ISceneEntry> entries) =>
        [.. entries.Select(entry => new SheetEntry(entry, entry.TellFields(tellTime, limits)))];

    private SheetHappening MakeHappening(SceneHappening one)
    {
        var words = SceneWords.TakeOrNotSeen(one.Words, limits.WordsLetters);
        if (one.SaidBy is not SceneSource.Program) words = SceneWords.Fill(SceneMessage.ItSeems, words);
        return new SheetHappening(tellTime(one.At), one.Who?.Tell() ?? "", words, one.SaidBy.Wire());
    }

    private static IReadOnlyList<SheetPoint> MakePoints(SceneMove move, Func<DateTimeOffset, string> tellTime)
    {
        List<SheetPoint> points = [];
        HashSet<string> times = [];
        foreach (var stretch in WayStretch.Find(move.Points))
        {
            var isAfterBreak = points.Count > 0;
            foreach (var point in stretch.Points)
            {
                // Two photos of one second would be two points with one name. A break there goes on to the next.
                var time = tellTime(point.At);
                if (!times.Add(time)) continue;

                points.Add(new SheetPoint(time, point.Percent, (int)Math.Round(point.Feet * 100), isAfterBreak));
                isAfterBreak = false;
            }
        }

        return points;
    }

    /// <summary>
    /// The first, and then the newest. The newest one that says it may be somebody else always stays, since what
    /// comes after it would else be told of the wrong one.
    /// </summary>
    private static IReadOnlyList<string> ShortenLines(IReadOnlyList<WayLine> all, int most)
    {
        if (all.Count <= most) return [.. all.Select(line => line.Words)];

        List<WayLine> kept = [.. all.TakeLast(most - 1)];
        if (all.Skip(1).LastOrDefault(line => line.IsDoubt) is { } doubt && !kept.Contains(doubt))
            kept = [doubt, .. all.TakeLast(Math.Max(1, most - 2))];
        return [all[0].Words, .. kept.Select(line => line.Words)];
    }

    /// <summary>The first and then the newest, with a break where the others were.</summary>
    private IReadOnlyList<SheetPoint> ShortenPoints(IReadOnlyList<SheetPoint> all)
    {
        if (all.Count <= limits.PathPoints) return all;

        var newest = all.TakeLast(limits.PathPoints - 1).ToList();
        return [all[0], newest[0] with { IsAfterBreak = true }, .. newest.Skip(1)];
    }
}

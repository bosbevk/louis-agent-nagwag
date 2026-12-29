using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Changes;

namespace Nagwag.Packs.Watch.Tests.Spotting.Changes;

/// <summary>One photo after another, three seconds apart, with the lines each one gives.</summary>
internal sealed class SceneRig
{
    private readonly SeenChanges _changes = new();
    private DateTimeOffset _at = new(2026, 12, 29, 20, 0, 0, TimeSpan.Zero);
    private long _number;

    /// <summary>What the last answer came to.</summary>
    public SceneNews Last { get; private set; } = new([], []);

    /// <summary>Every line so far.</summary>
    public List<string> Said { get; } = [];

    /// <summary>The next photo has these boxes. Gives its lines.</summary>
    public string[] Photo(params SpottedBox[] boxes) => Take(new Spotted(++_number, _at, boxes));

    /// <summary>The spotter couldn't look at the next photo. Gives its lines.</summary>
    public string[] NoLook(SpotterFailure why) => Take(new NotSpotted(++_number, _at, why, Cause: null));

    /// <summary>The same boxes on this many photos.</summary>
    public void Photos(int count, params SpottedBox[] boxes)
    {
        for (var photo = 0; photo < count; photo++) Photo(boxes);
    }

    /// <summary>An answer that comes after a later photo's.</summary>
    public string[] Late(params SpottedBox[] boxes) => Take(new Spotted(_number - 1, _at, boxes));

    /// <summary>No photo is taken for this long.</summary>
    public void Pause(TimeSpan time) => _at += time;

    /// <summary>A person standing with their middle here across, this wide and this sure.</summary>
    public static SpottedBox Person(double middle, double width = 0.1, double score = 0.9) =>
        SpottedBox.FromEdges(SpottedKind.Person, middle - width / 2, 0.3, middle + width / 2, 0.9, score);

    /// <summary>An animal low in the picture with its middle here.</summary>
    public static SpottedBox Animal(double middle) =>
        SpottedBox.FromEdges(SpottedKind.Animal, middle - 0.05, 0.7, middle + 0.05, 0.85, 0.9);

    /// <summary>Hands the answer over, three seconds after the one before.</summary>
    private string[] Take(SpotterAnswer answer)
    {
        _at += TimeSpan.FromSeconds(3);
        Last = _changes.Take(answer);
        string[] lines = [.. Last.Changes.Select(SceneWords.Of)];
        Said.AddRange(lines);
        return lines;
    }
}

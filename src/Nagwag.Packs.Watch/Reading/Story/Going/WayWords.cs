namespace Nagwag.Packs.Watch.Reading.Story.Going;

/// <summary>
/// Which way somebody goes, in a model's words. It guesses that from how they stand and is wrong as often as right, so
/// only the person finder's boxes say it.
/// </summary>
internal static class WayWords
{
    private static readonly string[] Ways =
    [
        " from left to right", " from right to left", " from the left to the right", " from the right to the left",
        " to the left", " to the right", " towards the left", " towards the right", " toward the left",
        " toward the right"
    ];

    /// <summary>How the words begin that say that somebody or something goes.</summary>
    private static readonly string[] Going =
        ["cross", "driv", "go", "head", "jog", "leav", "mov", "pass", "rid", "roll", "run", "step", "walk"];

    /// <summary>
    /// The words without the way across the picture: "walking to the left" is "walking". Whoever looks or points to the
    /// left still does.
    /// </summary>
    public static string LeaveOut(string words) => Goes(words)
        ? Ways.Aggregate(words, (left, way) => left.Replace(way, "", StringComparison.OrdinalIgnoreCase))
        : words;

    private static bool Goes(string words) => words.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Any(word => Array.Exists(Going, going => word.StartsWith(going, StringComparison.OrdinalIgnoreCase)));
}

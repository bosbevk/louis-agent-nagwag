namespace Nagwag.Packs.Watch.Reading.Story;

/// <summary>Finds a room landmark the current photo's reading explicitly puts a person at.</summary>
internal static class LandmarkWords
{
    private static readonly HashSet<string> Actions = new(StringComparer.OrdinalIgnoreCase)
    {
        "is", "kneels", "kneeling", "sits", "sitting", "stands", "standing", "stays", "types", "typing",
        "waits", "waiting", "works", "working"
    };

    private static readonly HashSet<string> Relations = new(StringComparer.OrdinalIgnoreCase)
        { "at", "beside", "by", "near" };

    private static readonly HashSet<string> Landmarks = new(StringComparer.OrdinalIgnoreCase)
        { "bed", "bench", "chair", "counter", "desk", "door", "doorway", "sofa", "table", "wall", "window" };

    /// <summary>Reads a short phrase such as "sits at the desk". Looking at the desk gives no place.</summary>
    public static string? FindInActivity(string activity)
    {
        var words = activity.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words is not [var action, var relation, var article, var landmark]) return null;
        if (!Actions.Contains(action) || !Relations.Contains(relation) || !Landmarks.Contains(landmark)) return null;

        var articleWord = article.ToLowerInvariant();
        return articleWord is "the" or "a" or "an"
            ? string.Join(' ', relation, article, landmark).ToLowerInvariant()
            : null;
    }
}

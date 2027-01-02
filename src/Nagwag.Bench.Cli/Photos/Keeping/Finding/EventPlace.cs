using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Storage.Closing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Finding;

/// <summary>
/// Where one event stands on the disk. It is only ever found by looking through the folder of all events, so no name
/// anybody gives can lead anywhere else.
/// </summary>
/// <param name="Name">The day and time it is named after.</param>
/// <param name="Path">Its folder's full path.</param>
internal sealed record EventPlace(EventName Name, string Path)
{
    /// <summary>
    /// Every folder here that is named as an event of ours, the oldest first. A link is left out, and so is a day that
    /// can't be looked into now.
    /// </summary>
    /// <exception cref="IOException">The folder of all events can't be looked into.</exception>
    public static IReadOnlyList<EventPlace> ListIn(string root)
    {
        if (!Directory.Exists(root) || PrivateFolder.IsLink(root)) return [];

        return
        [
            .. new DirectoryInfo(root).EnumerateDirectories().Where(day => EventName.IsDay(day.Name))
                .SelectMany(ListDay).OrderBy(one => one.Name.Began).ThenBy(one => one.Name.Number)
        ];
    }

    /// <summary>Where the event's files lie; none when no event of ours is there, or it can't be looked into.</summary>
    public EventPaths? Paths => Try(() => EventPaths.Find(Path));

    /// <summary>The event's index; none when it can't be read or is damaged.</summary>
    public KeptEvent? ReadIndex() => Try(() => Paths is { } paths ? KeptEvent.Read(paths.Agents) : null);

    /// <summary>What this look at the disk gives; none when the disk refuses it, which costs only that look.</summary>
    public static T? Try<T>(Func<T?> look) where T : class
    {
        try
        {
            return look();
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The events of one day.</summary>
    private static IEnumerable<EventPlace> ListDay(DirectoryInfo day)
    {
        var times = Try(() => IsNoLink(day) ? day.GetDirectories() : null) ?? [];
        return times.Select(time => Try(() => Find(day, time))).OfType<EventPlace>();
    }

    private static EventPlace? Find(DirectoryInfo day, DirectoryInfo time) =>
        IsNoLink(time) && EventName.Parse(day.Name, time.Name) is { } name
            ? new EventPlace(name, time.FullName)
            : null;

    private static bool IsNoLink(DirectoryInfo folder) => folder.LinkTarget is null;
}

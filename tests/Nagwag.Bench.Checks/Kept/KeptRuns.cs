using System.Globalization;
using System.Text.Json;

namespace Nagwag.Bench.Checks.Kept;

/// <summary>
/// Writes a run out as its file keeps it, finds the newest of those that are kept, and reads one back whole. What a run
/// came to is in the file for a person to read, and is worked out again when it is read.
/// </summary>
public static class KeptRuns
{
    /// <summary>What every run's file ends in.</summary>
    private const string Ending = ".json";

    /// <summary>How a file's name says when its run started, so the names stand in the order of the runs.</summary>
    private const string Stamp = "yyyyMMdd-HHmmss";

    /// <summary>The name of this run's file: when it started, and what it was of.</summary>
    public static string NameOf<TRun>(TRun run) where TRun : IKeptRun<TRun> =>
        $"{run.StartedAt.ToString(Stamp, CultureInfo.InvariantCulture)}-{run.Name}{Ending}";

    /// <summary>The run as its file holds it.</summary>
    public static string Write<TRun>(TRun run) where TRun : IKeptRun<TRun> => StrictJson.Write(run);

    /// <summary>
    /// The run this file holds. A file that lacks something the run needs, or holds something no run has, is refused
    /// whole with a <see cref="JsonException"/>, which says where.
    /// </summary>
    public static TRun Read<TRun>(string path) where TRun : class, IKeptRun<TRun> =>
        StrictJson.Read<TRun>(File.ReadAllText(path));

    /// <summary>
    /// The newest run in this folder that was of one of these, by the names of the files alone; none when there is no
    /// such run.
    /// </summary>
    public static string? FindNewest(string folder, params IReadOnlyList<string> names) => Directory.Exists(folder)
        ? Directory.GetFiles(folder).Where(file => FindWhatItWasOf(file) is { } of && names.Contains(of))
            .Max(StringComparer.Ordinal)
        : null;

    /// <summary>Why a run stopped, with this reason after any it was stopped for before.</summary>
    public static string AddReason(string? before, string why) => before is null ? why : $"{before}\n{why}";

    /// <summary>What the run in this file was of, by the file's name; none when that isn't the name of a run.</summary>
    private static string? FindWhatItWasOf(string path)
    {
        var name = Path.GetFileName(path);
        if (!name.EndsWith(Ending, StringComparison.Ordinal) || name.Length <= Stamp.Length + Ending.Length)
            return null;

        // The whole of what stands after the time counts, since one id can end in another.
        return name[Stamp.Length] == '-' && DateTime.TryParseExact(name[..Stamp.Length], Stamp,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            ? name[(Stamp.Length + 1)..^Ending.Length]
            : null;
    }
}

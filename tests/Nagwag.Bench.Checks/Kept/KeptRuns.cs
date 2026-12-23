using System.Text.Json;

namespace Nagwag.Bench.Checks.Kept;

/// <summary>
/// Writes a run out as its file keeps it, and reads a kept one back whole. What a run came to is in the file for a
/// person to read, and is worked out again when it is read.
/// </summary>
public static class KeptRuns
{
    /// <summary>The run as its file holds it.</summary>
    public static string Write<TRun>(TRun run) where TRun : IKeptRun<TRun> => StrictJson.Write(run);

    /// <summary>
    /// The run this file holds. A file that lacks something the run needs, or holds something no run has, is refused
    /// whole with a <see cref="JsonException"/>, which says where.
    /// </summary>
    public static TRun Read<TRun>(string path) where TRun : class, IKeptRun<TRun> =>
        StrictJson.Read<TRun>(File.ReadAllText(path));
}

using Nagwag.Bench.Checks.Kept;

namespace Nagwag.Bench.Checks.Looking.Results;

/// <summary>A whole run as results.json holds it.</summary>
/// <param name="Calls">Every call made, in order.</param>
/// <param name="Stopped">Why it ended before the last call; none when it didn't.</param>
public sealed record LookResults(IReadOnlyList<LookResult> Calls, string? Stopped = null)
{
    /// <summary>The file's name in the folder of the cases.</summary>
    public const string Name = "results.json";

    /// <summary>Writes the run in the place of what was written of it before, whole beside it first.</summary>
    public void Save(string path)
    {
        var saving = $"{path}.saving";
        File.WriteAllText(saving, StrictJson.Write(this));
        File.Move(saving, path, overwrite: true);
    }
}

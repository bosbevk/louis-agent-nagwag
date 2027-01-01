using Nagwag.Bench.Cli.Photos.Keeping.Saving;

namespace Nagwag.Bench.Cli.Photos.Keeping.Late;

/// <summary>A photo on the disk, in an event that began since the program did.</summary>
/// <param name="Folder">The full path of its event's folder.</param>
/// <param name="Number">Its number there, from 1.</param>
internal sealed record PhotoFile(string Folder, int Number)
{
    /// <summary>The full path of its file.</summary>
    public string FullName => EventPaths.OfNew(Folder).Photo(Number);
}

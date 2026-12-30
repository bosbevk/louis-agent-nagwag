using Nagwag.Bench.Cli.Versioning;

namespace Nagwag.Bench.Cli.Photos.Recording;

/// <summary>The published index of one run, with its frames in camera capture order.</summary>
/// <param name="Build">What identifies the build used in the run.</param>
/// <param name="Model">The selected model's name.</param>
/// <param name="Frames">The indexed stills and their readings, in capture order.</param>
/// <param name="Status">How the recording ended, when known.</param>
internal sealed record WatchTestIndex(BuildStamp Build, string Model, IReadOnlyList<WatchTestFrame> Frames,
    WatchTestStatus? Status)
{
    /// <summary>The version of this index file's format.</summary>
    public int SchemaVersion => 1;
}

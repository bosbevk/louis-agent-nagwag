namespace Nagwag.Bench.Cli.Photos.Recording;

/// <summary>How far the export got.</summary>
internal enum WatchTestStatus
{
    /// <summary>It is still recording or ended normally.</summary>
    Complete,

    /// <summary>Its count, size or waiting queue reached the limit.</summary>
    Full,

    /// <summary>It could not write the next file.</summary>
    WriteFailed
}

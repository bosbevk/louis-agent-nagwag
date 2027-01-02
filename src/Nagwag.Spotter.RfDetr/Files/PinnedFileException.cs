namespace Nagwag.Spotter.RfDetr.Files;

/// <summary>A file we know couldn't be had. It says which and why, and never where it was looked for.</summary>
public sealed class PinnedFileException(PinnedFileFault fault, string? fileName) : Exception
{
    /// <summary>Why it couldn't be had.</summary>
    public PinnedFileFault Fault { get; } = fault;

    /// <summary>The file's name, without its folder, or none when no one file is at fault.</summary>
    public string? FileName { get; } = fileName;

    /// <summary>
    /// What the system's own failure to reach a file comes to. That failure is left behind, since it names the path.
    /// </summary>
    internal static PinnedFileException For(Exception failure, string fileName)
    {
        var isMissing = failure is FileNotFoundException or DirectoryNotFoundException;
        return new(isMissing ? PinnedFileFault.Missing : PinnedFileFault.Unreadable, fileName);
    }
}

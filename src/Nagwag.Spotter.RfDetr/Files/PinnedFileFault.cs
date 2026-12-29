namespace Nagwag.Spotter.RfDetr.Files;

/// <summary>Why a file we know couldn't be had.</summary>
public enum PinnedFileFault
{
    /// <summary>The file, or its folder, isn't there.</summary>
    Missing,

    /// <summary>It is there, or something is in its place, and it can't be read.</summary>
    Unreadable,

    /// <summary>It isn't the file we know.</summary>
    OtherFile
}

namespace Nagwag.Spotter.RfDetr.Files;

/// <summary>Why a file we know couldn't be had.</summary>
public enum PinnedFileFault
{
    /// <summary>The file, or its folder, isn't there.</summary>
    Missing,

    /// <summary>It is there, or something is in its place, and it can't be read or loaded.</summary>
    Unreadable,

    /// <summary>It isn't the file we know.</summary>
    OtherFile,

    /// <summary>Something we don't know lies beside the files, where nothing else may.</summary>
    ExtraFile,

    /// <summary>The files we know are for another kind of computer, so none was looked for.</summary>
    OtherSystem
}

namespace Nagwag.Storage;

/// <summary>Where a replace failed, which says what it left on the disk.</summary>
public enum ReplaceStage
{
    /// <summary>
    /// Opening the folder, reading or refusing its file system, or making or writing the temporary file: the target
    /// is untouched.
    /// </summary>
    Write,

    /// <summary>Syncing the temporary file: the target is untouched.</summary>
    FileSync,

    /// <summary>The rename over the target: the target is as it was.</summary>
    Rename,

    /// <summary>
    /// Syncing the folder after the rename: the target is whole, but which content a power cut keeps is unknown.
    /// </summary>
    FolderSync,
}

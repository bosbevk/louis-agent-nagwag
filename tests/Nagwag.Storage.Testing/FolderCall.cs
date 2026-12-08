namespace Nagwag.Storage.Testing;

/// <summary>Each call a replace makes on its folder, which a test can fail or hold.</summary>
public enum FolderCall
{
    /// <summary>The folder's open, with its lock.</summary>
    OpenFolder,

    /// <summary>The read of the folder's file system, before anything is made.</summary>
    ReadFileSystem,

    /// <summary>The temporary file's create.</summary>
    CreateTemporary,

    /// <summary>The content's write into the temporary file.</summary>
    Write,

    /// <summary>The temporary file's sync.</summary>
    SyncFile,

    /// <summary>The rename over the target.</summary>
    Rename,

    /// <summary>The folder's sync, after the rename.</summary>
    SyncFolder,

    /// <summary>The temporary file's removal after a failure.</summary>
    Delete,
}

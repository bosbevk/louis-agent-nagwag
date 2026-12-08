namespace Nagwag.Storage.Failures;

/// <summary>
/// A replace that failed: the file it was replacing, the stage it failed at, and the operating system's own failure
/// inside it. It carries no text of ours.
/// </summary>
public sealed class ReplaceFailedException : IOException
{
    /// <summary>The target, the stage, and what the operating system said.</summary>
    public ReplaceFailedException(string target, ReplaceStage stage, Exception failure)
        : base(null, failure)
    {
        Target = target;
        Stage = stage;
    }

    /// <summary>The full path of the file being replaced.</summary>
    public string Target { get; }

    /// <summary>Where the replace failed.</summary>
    public ReplaceStage Stage { get; }

    /// <summary>
    /// Whether this call leaves the target either as it was before or with the new content, with no telling which
    /// a power cut keeps until it is read: only when the folder's sync failed after the rename.
    /// </summary>
    public bool IsDurableStateUncertain => Stage == ReplaceStage.FolderSync;
}

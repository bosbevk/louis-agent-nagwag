namespace Nagwag.Storage.Failures;

/// <summary>
/// A folder that couldn't be made private, or a file in it that lets in somebody else. It carries no text of ours.
/// </summary>
public sealed class FolderNotPrivateException : IOException
{
    /// <summary>What stays open, and what the operating system said when it refused something.</summary>
    public FolderNotPrivateException(string place, Exception? failure = null)
        : base(null, failure) =>
        Place = place;

    /// <summary>The full path of the folder, or of the file in it that lets in somebody else.</summary>
    public string Place { get; }
}

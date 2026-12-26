using System.Runtime.Versioning;
using Nagwag.Storage.Failures;

namespace Nagwag.Storage.Closing;

/// <summary>
/// A folder for what only the person at this computer should see. On Windows it lets in them, Windows itself and its
/// administrators, and on Linux its own user alone.
/// </summary>
public static class PrivateFolder
{
    private const UnixFileMode ItsUserAlone =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    /// <summary>Every file, a hidden one too, and one that can't be looked at is a failure.</summary>
    private static readonly EnumerationOptions EveryFile = new()
    {
        AttributesToSkip = FileAttributes.None,
        IgnoreInaccessible = false
    };

    /// <summary>
    /// Makes the folder at this full path, or closes the one that is there to everybody else again. When it can't, when
    /// it is only a link, or when a file in it lets in others, it throws <see cref="FolderNotPrivateException"/>.
    /// </summary>
    public static void Make(string path)
    {
        // The top of a disk has nothing above it, and closing that would shut the whole disk.
        var above = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path));
        if (above is null || !Path.IsPathFullyQualified(path)) throw new ArgumentException(null, nameof(path));

        string? open;
        try
        {
            // The folders above are ordinary ones, so they are made first, the ordinary way.
            Directory.CreateDirectory(above);
            // Looked at before anything is closed, since closing a link says nothing of the folder it leads to.
            open = IsLink(path) ? path : Close(path);
        }
        // .NET gives the last two for a place that keeps no rights, and for a refusal of Windows' it has no name for.
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or NotSupportedException
                                            or InvalidOperationException)
        {
            throw new FolderNotPrivateException(path, failure);
        }

        if (open is not null) throw new FolderNotPrivateException(open);
    }

    /// <summary>
    /// Whether this path is only a link to a folder somewhere else, a junction on Windows too. Such a folder is never
    /// private, and nothing should be cleaned up in it.
    /// </summary>
    public static bool IsLink(string path)
    {
        // On Linux a path with a separator at its end means the folder behind the link.
        var itself = Path.TrimEndingDirectorySeparator(path);
        return new DirectoryInfo(itself).LinkTarget is not null;
    }

    /// <summary>Closes the folder the way this system does it, and gives what is still open, if anything.</summary>
    private static string? Close(string path) =>
        OperatingSystem.IsWindows() ? CloseOnWindows(path) : CloseOnLinux(path);

    /// <summary>Closes the folder to all but the three, and gives what still lets in others, if anything.</summary>
    [SupportedOSPlatform("windows")]
    private static string? CloseOnWindows(string path)
    {
        var folder = new DirectoryInfo(path);
        // A new one is closed from its first moment, and one that was there already is closed by the second line.
        folder.Create(WindowsRights.OfAPrivateFolder());
        folder.SetAccessControl(WindowsRights.OfAPrivateFolder());
        if (WindowsRights.LetsInOthers(folder.GetAccessControl())) return path;

        // A file may have rights of its own, and those count whatever the folder says.
        return folder.EnumerateFiles("*", EveryFile).FirstOrDefault(WindowsRights.LetsInOthers)?.FullName;
    }

    /// <summary>
    /// Closes the folder to all but its own user, and gives it back when it is still open. No file in it can be
    /// reached by anybody else then.
    /// </summary>
    [UnsupportedOSPlatform("windows")]
    private static string? CloseOnLinux(string path)
    {
        Directory.CreateDirectory(path, ItsUserAlone);
        File.SetUnixFileMode(path, ItsUserAlone);
        return File.GetUnixFileMode(path) == ItsUserAlone ? null : path;
    }
}

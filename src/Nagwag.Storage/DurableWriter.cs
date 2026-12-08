using System.ComponentModel;
using System.Runtime.InteropServices;
using Nagwag.Storage.Failures;
using Nagwag.Storage.Platform;

namespace Nagwag.Storage;

/// <summary>
/// Replaces a file so that a power cut leaves what was there before the call, which may be nothing, or the new
/// content, never a mix; when <see cref="Replace"/> returns, the new content is on the disk. Each target has one
/// writer at a time, by its caller's own rule, and the folder's lock refuses a second for the whole replace.
/// </summary>
/// <remarks>
/// The framework's <c>OsFolderSync</c> is the pattern: a temporary file beside the target, synced, renamed over it
/// and the folder synced. Here every name is anchored to one opened folder, and a failed rename stays a failed
/// rename, never a copy.
/// </remarks>
public sealed class DurableWriter
{
    /// <summary>The temporary file's name is the target's whole name with this after it.</summary>
    public const string TemporarySuffix = ".saving";

    private readonly IStoragePlatform _platform;

    /// <summary>
    /// A writer for this machine: on Linux on x86-64 or arm64, and refused with
    /// <see cref="PlatformNotSupportedException"/> anywhere else, never a weaker one in its place.
    /// </summary>
    public static DurableWriter Create() => For(OperatingSystem.IsLinux(), RuntimeInformation.ProcessArchitecture);

    /// <summary>The answer <see cref="Create"/> gives, for any system, so each one is tested on any machine.</summary>
    internal static DurableWriter For(bool linux, Architecture architecture) =>
        linux && architecture is Architecture.X64 or Architecture.Arm64
            ? new DurableWriter(new LinuxPlatform())
            : throw new PlatformNotSupportedException();

    /// <summary>A writer over the given platform; only the two friends make one this way.</summary>
    internal DurableWriter(IStoragePlatform platform) => _platform = platform;

    /// <summary>
    /// Puts the content in place of the target, a full path whose name doesn't end in the suffix. A started replace
    /// runs to its end, and any failure of I/O throws <see cref="ReplaceFailedException"/>, naming where it failed.
    /// </summary>
    public void Replace(string target, ReadOnlySpan<byte> content)
    {
        // A path the program's own folder would complete, a name that could be another target's temporary file, or a
        // NUL, where Linux would cut the name short so the temporary file and the target were one, is the caller's
        // mistake, not a failure of I/O.
        var name = Path.GetFileName(target);
        if (!Path.IsPathFullyQualified(target) || target.Contains('\0') || name.Length == 0 || IsTemporaryName(name))
        {
            throw new ArgumentException(null, nameof(target));
        }

        var temporary = $"{name}{TemporarySuffix}";
        using var folder = OpenAllowedFolder(target);

        WriteTemporary(folder, target, temporary, content);

        // A failed rename leaves the target as it was; the temporary file goes and nothing is copied.
        try
        {
            folder.Rename(temporary, name);
        }
        catch (Exception failure) when (IsFailureOfInputOutput(failure))
        {
            RemoveQuietly(folder, temporary);
            throw new ReplaceFailedException(target, ReplaceStage.Rename, failure);
        }

        // The rename has replaced the target already, so a failure here can't put the old one back.
        try
        {
            folder.Sync();
        }
        catch (Exception failure) when (IsFailureOfInputOutput(failure))
        {
            throw new ReplaceFailedException(target, ReplaceStage.FolderSync, failure);
        }
    }

    /// <summary>
    /// Opens and locks the target's folder, and lets it go again unless its file system is one the writer trusts.
    /// </summary>
    private IStorageFolder OpenAllowedFolder(string target)
    {
        var folder = OpenTargetFolder(target);
        FolderFileSystem fileSystem;
        try
        {
            fileSystem = folder.FileSystem;
        }
        catch (Exception failure) when (IsFailureOfInputOutput(failure))
        {
            folder.Dispose();
            throw new ReplaceFailedException(target, ReplaceStage.Write, failure);
        }

        if (SupportedFileSystems.Allows(fileSystem))
        {
            return folder;
        }

        folder.Dispose();
        throw new ReplaceFailedException(target, ReplaceStage.Write, new NotSupportedException());
    }

    /// <summary>Opens and locks the folder the target is in.</summary>
    private IStorageFolder OpenTargetFolder(string target)
    {
        try
        {
            return _platform.OpenFolder(Path.GetDirectoryName(target)!);
        }
        catch (Exception failure) when (IsFailureOfInputOutput(failure))
        {
            throw new ReplaceFailedException(target, ReplaceStage.Write, failure);
        }
    }

    /// <summary>
    /// Writes the content into the temporary file and syncs it. A failure here leaves the target untouched and takes
    /// the temporary file away again.
    /// </summary>
    private static void WriteTemporary(
        IStorageFolder folder, string target, string temporary, ReadOnlySpan<byte> content)
    {
        var stage = ReplaceStage.Write;
        try
        {
            using var file = folder.CreateTemporary(temporary);
            folder.Write(file, content);
            stage = ReplaceStage.FileSync;
            folder.SyncFile(file);
        }
        catch (Exception failure) when (IsFailureOfInputOutput(failure))
        {
            RemoveQuietly(folder, temporary);
            throw new ReplaceFailedException(target, stage, failure);
        }
    }

    /// <summary>
    /// Takes the temporary file away after a failure. A removal that fails never hides the failure that came first,
    /// and the next replace removes what it left.
    /// </summary>
    private static void RemoveQuietly(IStorageFolder folder, string temporary)
    {
        try
        {
            folder.Delete(temporary);
        }
        catch (Exception failure) when (IsFailureOfInputOutput(failure))
        {
        }
    }

    /// <summary>A name that ends in the suffix could be another target's temporary file.</summary>
    private static bool IsTemporaryName(string name) => name.EndsWith(TemporarySuffix, StringComparison.Ordinal);

    /// <summary>
    /// A failure of the disk or the folder: Linux's calls throw Win32Exception with the errno, and .NET's own file
    /// calls IOException or, for a permission, UnauthorizedAccessException.
    /// </summary>
    private static bool IsFailureOfInputOutput(Exception failure) =>
        failure is IOException or Win32Exception or UnauthorizedAccessException;
}

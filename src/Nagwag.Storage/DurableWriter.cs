using System.ComponentModel;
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

    /// <summary>A writer over the given platform; only the two friends make one this way.</summary>
    internal DurableWriter(IStoragePlatform platform) => _platform = platform;

    /// <summary>
    /// Puts the content in place of the target, a full path. A started replace runs to its end, and any failure of
    /// I/O throws <see cref="ReplaceFailedException"/>, naming where it failed.
    /// </summary>
    public void Replace(string target, ReadOnlySpan<byte> content)
    {
        var name = Path.GetFileName(target);
        var temporary = $"{name}{TemporarySuffix}";
        using var folder = OpenFolder(target);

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

    private IStorageFolder OpenFolder(string target)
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

    // Everything up to the file's sync leaves the target untouched, and takes its temporary file away again.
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

    // A removal that fails never hides the failure that came first; the next replace overwrites what it left.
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

    // Linux's calls throw Win32Exception with the errno; .NET's own file calls throw IOException or, for a
    // permission, UnauthorizedAccessException.
    private static bool IsFailureOfInputOutput(Exception failure) =>
        failure is IOException or Win32Exception or UnauthorizedAccessException;
}

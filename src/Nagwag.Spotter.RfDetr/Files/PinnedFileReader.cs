using System.Security.Cryptography;

namespace Nagwag.Spotter.RfDetr.Files;

/// <summary>
/// Reads a file we know, and hands out its bytes only when they are the very ones. Whoever asks uses those bytes and
/// never opens the path again, so nobody can swap the file between the check and the use.
/// </summary>
public static class PinnedFileReader
{
    /// <summary>The file's bytes, from this folder, which is named by its full path.</summary>
    /// <exception cref="ArgumentException">The folder isn't a full path.</exception>
    /// <exception cref="PinnedFileException">The file is missing, can't be read or is another one.</exception>
    public static async Task<byte[]> ReadAsync(string folder, PinnedFile file, CancellationToken cancellationToken)
    {
        RequireFullPath(folder);

        try
        {
            await using var stream = Open(Path.Combine(folder, file.Name), file);
            var bytes = new byte[file.Length];
            await stream.ReadExactlyAsync(bytes, cancellationToken);

            // The hash is of the array that is handed out, never of a second read.
            RequireHash(SHA256.HashData(bytes), file);
            return bytes;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            throw PinnedFileException.For(failure, file.Name);
        }
    }

    /// <summary>Refuses a folder that would be looked for from wherever the program stands.</summary>
    internal static void RequireFullPath(string folder)
    {
        if (!Path.IsPathFullyQualified(folder))
            throw new ArgumentException(null, nameof(folder));
    }

    /// <summary>
    /// Opens the file so that others may read it and nobody may write it, and refuses one of another length before a
    /// byte of it is read.
    /// </summary>
    internal static FileStream Open(string path, PinnedFile file)
    {
        var stream = new FileStream(
            path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 0, useAsync: true);
        if (stream.Length == file.Length)
            return stream;

        stream.Dispose();
        throw new PinnedFileException(PinnedFileFault.OtherFile, file.Name);
    }

    /// <summary>Refuses bytes whose SHA-256 is another than the file's.</summary>
    internal static void RequireHash(byte[] hash, PinnedFile file)
    {
        if (Convert.ToHexStringLower(hash) != file.Sha256)
            throw new PinnedFileException(PinnedFileFault.OtherFile, file.Name);
    }
}

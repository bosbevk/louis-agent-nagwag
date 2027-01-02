using System.Security.Cryptography;

namespace Nagwag.Spotter.RfDetr.Files;

/// <summary>
/// The files of one folder, each checked to be the very one and held open until they are let go. It is for files the
/// system loads from a path, such as a library, which on Windows nobody can then change before they are loaded.
/// </summary>
public sealed class HeldFiles : IDisposable
{
    private readonly List<FileStream> _streams = [];

    private HeldFiles()
    {
    }

    /// <summary>The held files' full paths, in the order they were asked for.</summary>
    public IReadOnlyList<string> Paths => [.. _streams.Select(stream => stream.Name)];

    /// <summary>
    /// Checks and holds these files of this folder, which is named by its full path. The folder may hold nothing else.
    /// </summary>
    /// <exception cref="ArgumentException">The folder isn't a full path.</exception>
    /// <exception cref="PinnedFileException">
    /// A file is missing, can't be read or is another one, something else lies in the folder, or a link leads there.
    /// None stays held.
    /// </exception>
    public static async Task<HeldFiles> HoldAsync(
        string folder, IReadOnlyList<PinnedFile> files, CancellationToken cancellationToken)
    {
        PinnedFileReader.RequireFullPath(folder);

        var held = new HeldFiles();
        try
        {
            foreach (var file in files)
                await held.AddAsync(folder, file, cancellationToken);

            // Looked at last, once none of the listed ones can change any more.
            RefuseOthers(folder, files);
            RefuseLinks(folder, files);
            return held;
        }
        catch
        {
            held.Dispose();
            throw;
        }
    }

    /// <summary>Lets every file go.</summary>
    public void Dispose()
    {
        foreach (var stream in _streams)
            stream.Dispose();
    }

    /// <summary>Refuses a folder that holds anything beside these files, a folder of its own too.</summary>
    private static void RefuseOthers(string folder, IReadOnlyList<PinnedFile> files)
    {
        var known = files.Select(file => file.Name).ToHashSet(StringComparer.Ordinal);
        var other = Directory.EnumerateFileSystemEntries(folder)
            .Select(Path.GetFileName)
            .FirstOrDefault(name => !known.Contains(name!));
        if (other is not null)
            throw new PinnedFileException(PinnedFileFault.ExtraFile, other);
    }

    /// <summary>
    /// Refuses files that are reached through a link. A held file can't be swapped, but a link on the way to it can be
    /// led elsewhere, and the system would then load what lies there.
    /// </summary>
    private static void RefuseLinks(string folder, IReadOnlyList<PinnedFile> files)
    {
        for (var above = new DirectoryInfo(folder); above is not null; above = above.Parent)
            RefuseLink(above, fileName: null);
        foreach (var file in files)
            RefuseLink(new FileInfo(Path.Combine(folder, file.Name)), file.Name);
    }

    /// <summary>Refuses one place that is a link, or that can't be asked whether it is.</summary>
    private static void RefuseLink(FileSystemInfo place, string? fileName)
    {
        try
        {
            if (place.LinkTarget is null)
                return;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            throw new PinnedFileException(PinnedFileFault.Unreadable, fileName);
        }

        throw new PinnedFileException(PinnedFileFault.Linked, fileName);
    }

    /// <summary>Holds one file, then checks it through the handle that holds it.</summary>
    private async Task AddAsync(string folder, PinnedFile file, CancellationToken cancellationToken)
    {
        try
        {
            var stream = PinnedFileReader.Open(Path.Combine(folder, file.Name), file);
            _streams.Add(stream);
            PinnedFileReader.RequireHash(await SHA256.HashDataAsync(stream, cancellationToken), file);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            throw PinnedFileException.For(failure, file.Name);
        }
    }
}

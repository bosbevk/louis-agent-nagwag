using System.IO.Compression;
using System.Security.Cryptography;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Bench.Checks.Unpacking;

/// <summary>
/// Puts a runtime's files out of the zip files they come in into one folder. Each zip is checked before it is opened,
/// each file is taken by our own name for it and never by the zip's, and the folder gets its name only when every file
/// in it is right.
/// </summary>
public static class RuntimeUnpacker
{
    /// <summary>What the folder's name gets while the files are written and checked.</summary>
    private const string Unfinished = ".new";

    /// <summary>Unpacks the files of these into this folder, which isn't there yet.</summary>
    /// <exception cref="ArgumentException">The folder isn't a full path.</exception>
    public static async Task<UnpackOutcome> UnpackAsync(
        IReadOnlyList<UnpackSource> sources, string folder, CancellationToken cancellationToken)
    {
        if (!Path.IsPathFullyQualified(folder))
            throw new ArgumentException(null, nameof(folder));
        if (Path.Exists(folder))
            return new UnpackOutcome(UnpackEnding.AlreadyThere);
        if (!sources.All(source => File.Exists(source.Path)))
            return new UnpackOutcome(UnpackEnding.NoWheel);

        var opened = new List<OpenedSource>();
        try
        {
            foreach (var source in sources)
            {
                if (await OpenedSource.OpenAsync(source, cancellationToken) is not { } open)
                    return new UnpackOutcome(UnpackEnding.AnotherWheel);
                opened.Add(open);
            }

            var outcome = await WriteAsync(opened, folder + Unfinished, cancellationToken);
            if (outcome.Ending == UnpackEnding.Unpacked)
                Directory.Move(folder + Unfinished, folder);

            return outcome;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return new UnpackOutcome(UnpackEnding.CannotWrite);
        }
        finally
        {
            foreach (var open in opened)
                open.Dispose();
        }
    }

    /// <summary>
    /// Writes each file into the unfinished folder and checks them all there. That folder is left only when all are
    /// right.
    /// </summary>
    private static async Task<UnpackOutcome> WriteAsync(
        IReadOnlyList<OpenedSource> sources, string unfinished, CancellationToken cancellationToken)
    {
        // Every one is looked at first, so a zip with a file of another length has nothing written at all.
        var entries = sources.SelectMany(source => source.FindEntries()).ToList();
        var other = entries.FirstOrDefault(pair => pair.Entry?.Length != pair.File.Length);
        if (other.File is not null)
            return new UnpackOutcome(UnpackEnding.AnotherFile, other.File.Name);

        // What a run that was cut off left behind.
        Remove(unfinished);
        Directory.CreateDirectory(unfinished);
        try
        {
            foreach (var (file, entry) in entries)
                await entry!.ExtractToFileAsync(Path.Combine(unfinished, file.Name), cancellationToken);

            // The same check as before a load: each length and hash, and nothing beside them.
            PinnedFile[] files = [.. entries.Select(pair => pair.File)];
            (await HeldFiles.HoldAsync(unfinished, files, cancellationToken)).Dispose();
            return new UnpackOutcome(UnpackEnding.Unpacked);
        }
        catch (PinnedFileException wrong)
        {
            Remove(unfinished);
            return new UnpackOutcome(UnpackEnding.AnotherFile, wrong.FileName);
        }
        catch
        {
            Remove(unfinished);
            throw;
        }
    }

    /// <summary>Takes the unfinished folder away, if there is one.</summary>
    private static void Remove(string unfinished)
    {
        if (Directory.Exists(unfinished))
            Directory.Delete(unfinished, recursive: true);
    }

    /// <summary>A zip that was found to be the one we know, and is held open.</summary>
    private sealed class OpenedSource(UnpackSource source, FileStream stream, ZipArchive zip) : IDisposable
    {
        /// <summary>Opens it, or gives none when it is another one, which is never opened as a zip.</summary>
        public static async Task<OpenedSource?> OpenAsync(UnpackSource source, CancellationToken cancellationToken)
        {
            // Held for reading only, so the file that is opened as a zip is the one that was hashed.
            var stream = new FileStream(source.Path, FileMode.Open, FileAccess.Read, FileShare.Read);
            try
            {
                var hash = await SHA256.HashDataAsync(stream, cancellationToken);
                if (Convert.ToHexStringLower(hash) == source.Sha256)
                {
                    stream.Position = 0;
                    var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
                    return new OpenedSource(source, stream, zip);
                }
            }
            catch
            {
                await stream.DisposeAsync();
                throw;
            }

            await stream.DisposeAsync();
            return null;
        }

        /// <summary>Each file we take from it, with its place in the zip or none.</summary>
        public IEnumerable<(PinnedFile File, ZipArchiveEntry? Entry)> FindEntries() =>
            source.Files.Select(file => (file, zip.GetEntry(source.Inside + file.Name)));

        /// <summary>Closes it.</summary>
        public void Dispose()
        {
            zip.Dispose();
            stream.Dispose();
        }
    }
}

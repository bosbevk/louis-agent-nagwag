using System.IO.Compression;
using System.Security.Cryptography;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Bench.Checks.Unpacking;

/// <summary>
/// Puts the runtime's files out of their wheel, which is a zip file, into the runtime folder. The wheel is checked
/// before it is opened, each file is taken by our own name for it and never by the zip's, and the folder gets its name
/// only when every file in it is right.
/// </summary>
public static class RuntimeUnpacker
{
    /// <summary>The runtime folder's name, inside the spotter's folder.</summary>
    private const string RuntimeFolder = "runtime";

    /// <summary>What the folder is called while the files are written and checked.</summary>
    private const string UnfinishedFolder = "runtime.new";

    /// <summary>Where this wheel keeps its libraries.</summary>
    private const string InTheWheel = "openvino/libs/";

    /// <summary>Unpacks these files of the wheel with this SHA-256 into the runtime folder of the spotter's.</summary>
    /// <exception cref="ArgumentException">The spotter's folder isn't a full path.</exception>
    public static async Task<UnpackOutcome> UnpackAsync(
        string wheel, string wheelSha256, string folder, IReadOnlyList<PinnedFile> files,
        CancellationToken cancellationToken)
    {
        if (!Path.IsPathFullyQualified(folder))
            throw new ArgumentException(null, nameof(folder));

        var runtime = Path.Combine(folder, RuntimeFolder);
        if (Path.Exists(runtime))
            return new UnpackOutcome(UnpackEnding.AlreadyThere);
        if (!File.Exists(wheel))
            return new UnpackOutcome(UnpackEnding.NoWheel);

        try
        {
            // Held for reading only, so the file that is opened as a zip is the one that was hashed.
            await using var stream = new FileStream(wheel, FileMode.Open, FileAccess.Read, FileShare.Read);
            var hash = await SHA256.HashDataAsync(stream, cancellationToken);
            if (Convert.ToHexStringLower(hash) != wheelSha256)
                return new UnpackOutcome(UnpackEnding.AnotherWheel);

            stream.Position = 0;
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            var unfinished = Path.Combine(folder, UnfinishedFolder);
            var outcome = await WriteAsync(zip, unfinished, files, cancellationToken);
            if (outcome.Ending == UnpackEnding.Unpacked)
                Directory.Move(unfinished, runtime);

            return outcome;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return new UnpackOutcome(UnpackEnding.CannotWrite);
        }
    }

    /// <summary>
    /// Writes each file into the unfinished folder and checks them all there. That folder is left only when all are
    /// right.
    /// </summary>
    private static async Task<UnpackOutcome> WriteAsync(
        ZipArchive zip, string unfinished, IReadOnlyList<PinnedFile> files, CancellationToken cancellationToken)
    {
        // Every one is looked at first, so a wheel with a file of another length has nothing written at all.
        var entries = files.Select(file => (File: file, Entry: zip.GetEntry(InTheWheel + file.Name))).ToList();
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
}

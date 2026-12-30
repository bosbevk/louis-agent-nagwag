using System.Text.Json;
using System.Text.Json.Serialization;
using Nagwag.Bench.Cli.Photos.Recording.Evidence;
using Nagwag.Storage.Closing;

namespace Nagwag.Bench.Cli.Photos.Recording;

/// <summary>Writes one test's images and index into its own subfolder of the person's chosen destination.</summary>
internal sealed class WatchTestDestination
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        WriteIndented = true
    };

    private WatchTestDestination(string folder) => Folder = folder;

    /// <summary>Where the test's files are kept.</summary>
    public string Folder { get; }

    /// <summary>Opens a new private folder on a local Windows drive, refusing directory links.</summary>
    public static WatchTestDestination? TryOpen(string parent)
    {
        if (!Path.IsPathFullyQualified(parent)) return null;

        var destination = new DirectoryInfo(parent);
        if (!IsLocal(destination) || !IsOrdinary(destination)) return null;

        var started = TimeProvider.System.GetUtcNow();
        var name = FormattableString.Invariant($"eye-test-recording-{started:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}");
        var folder = Path.Combine(destination.FullName, name);
        if (Path.Exists(folder)) return null;

        PrivateFolder.Make(folder);
        return IsOrdinary(new DirectoryInfo(folder)) ? new WatchTestDestination(folder) : null;
    }

    /// <summary>Publishes a reading and its whole set of JPEGs together in the index.</summary>
    public void WriteEvidence(WatchTestIndex index, IReadOnlyList<WatchTestImage> images)
    {
        RequireFolder();
        var files = new List<string>(images.Count);
        try
        {
            foreach (var image in images) CreateFile(image.FileName, image.Jpeg.Span, files);
            WriteIndex(index);
        }
        catch (Exception fault) when (IsFileFailure(fault))
        {
            foreach (var file in files) RemoveNewFile(file);
            throw;
        }
    }

    /// <summary>Replaces the index in one move so a stopped run retains its last complete index.</summary>
    public void WriteIndex(WatchTestIndex index)
    {
        RequireFolder();
        var indexFile = Path.Combine(Folder, "index.json");
        var files = new List<string>(1);
        try
        {
            CreateFile("index.json.writing", JsonSerializer.SerializeToUtf8Bytes(index, Json), files);
            File.Move(files[0], indexFile, overwrite: true);
        }
        finally
        {
            foreach (var file in files) RemoveNewFile(file);
        }
    }

    /// <summary>Whether the test output couldn't be written to the chosen destination.</summary>
    public static bool IsFileFailure(Exception fault) =>
        fault is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;

    private void RequireFolder()
    {
        if (!IsOrdinary(new DirectoryInfo(Folder))) throw new DirectoryNotFoundException();
    }

    private void CreateFile(string name, ReadOnlySpan<byte> bytes, List<string> files)
    {
        var path = Path.Combine(Folder, name);
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        files.Add(path);
        file.Write(bytes);
    }

    private void RemoveNewFile(string file)
    {
        try
        {
            if (IsOrdinary(new DirectoryInfo(Folder))) File.Delete(file);
        }
        catch (Exception fault) when (IsFileFailure(fault))
        {
            // Leave the last complete index intact even when there is no access to clean up a partial file.
        }
    }

    private static bool IsLocal(DirectoryInfo path)
    {
        if (!OperatingSystem.IsWindows()) return false;
        var root = path.Root.FullName;
        return root.Length == 3 && root[1] == ':' &&
               new DriveInfo(root).DriveType is DriveType.Fixed or DriveType.Removable;
    }

    private static bool IsOrdinary(DirectoryInfo path)
    {
        for (DirectoryInfo? checkedPath = path; checkedPath is not null; checkedPath = checkedPath.Parent)
        {
            if (!checkedPath.Exists || checkedPath.Attributes.HasFlag(FileAttributes.ReparsePoint)) return false;
        }

        return true;
    }
}

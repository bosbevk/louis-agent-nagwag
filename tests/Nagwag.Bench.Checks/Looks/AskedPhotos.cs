using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages.Holes.Looks;
using Nagwag.Bench.Checks.Messages.Looks;

namespace Nagwag.Bench.Checks.Looks;

/// <summary>
/// The photos a person asks to have looked at, or why there are none. They lie outside the repository, which is
/// public, and so does the folder their marked copies go to.
/// </summary>
/// <param name="Files">The photos, by their names.</param>
/// <param name="MarkedFolder">Where the marked copies go: a folder of their own beside the photos.</param>
/// <param name="WhyNone">Why nothing is looked at; none when something is.</param>
public sealed record AskedPhotos(IReadOnlyList<string> Files, string MarkedFolder, string? WhyNone = null)
{
    /// <summary>The file at the root of the repository.</summary>
    private const string RootFile = "Nagwag.slnx";

    /// <summary>The photos in the folder this path names.</summary>
    public static AskedPhotos From(string path)
    {
        var folder = Path.GetFullPath(path);
        var marked = Path.Combine(folder, "marked");
        if (IsInTheRepository(folder)) return None(LooksUserText.InTheRepository);
        if (!Directory.Exists(folder)) return None(LooksUserText.NoPhotos);

        string[] files = [.. Directory.EnumerateFiles(folder, "*.jpg").Order(StringComparer.OrdinalIgnoreCase)];
        return files.Length == 0 ? None(LooksUserText.NoPhotos) : new AskedPhotos(files, marked);

        AskedPhotos None(LooksUserText why)
        {
            var named = new PhotoFolderHoles(folder);
            return new AskedPhotos([], marked, MessageText.Format(why, named));
        }
    }

    /// <summary>Whether this folder, or one it is in, is the root of the repository or of a copy of it.</summary>
    internal static bool IsInTheRepository(string folder)
    {
        for (var above = new DirectoryInfo(folder); above is not null; above = above.Parent)
            if (File.Exists(Path.Combine(above.FullName, RootFile)))
                return true;
        return false;
    }
}

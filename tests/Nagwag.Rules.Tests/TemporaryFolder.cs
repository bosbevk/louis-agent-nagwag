namespace Nagwag.Rules.Tests;

/// <summary>
/// A folder of its own in the machine's temporary space, for a test to plant a tree in and take away.
/// </summary>
public static class TemporaryFolder
{
    /// <summary>The path of a new folder's place. The folder itself is made when the first file goes into it.</summary>
    public static string Make() => Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    /// <summary>Takes the folder and all it holds away, if a test made it.</summary>
    public static void Remove(string folder)
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    }
}

namespace Nagwag.Bench.Cli.Photos.Keeping;

/// <summary>Takes away a folder that nothing is in. What a person put in one keeps it.</summary>
internal static class EmptyFolder
{
    /// <summary>Takes this one away, and says no when it stays or was never there.</summary>
    public static bool TryRemove(string path)
    {
        try
        {
            Directory.Delete(path, recursive: false);
            return true;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

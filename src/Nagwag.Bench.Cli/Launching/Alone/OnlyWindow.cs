namespace Nagwag.Bench.Cli.Launching.Alone;

/// <summary>
/// Keeps a second window of this person's from watching the same Eye. Each window holds a file open that no other can
/// open then, and Windows lets go of it however the window ends, in a crash too.
/// </summary>
internal sealed class OnlyWindow : IDisposable
{
    /// <summary>What Windows answers when another program has the file, as .NET gives it.</summary>
    /// <seealso href="https://learn.microsoft.com/windows/win32/debug/system-error-codes--0-499-">
    /// Microsoft: ERROR_SHARING_VIOLATION
    /// </seealso>
    private const int HeldByAnother = unchecked((int)0x80070020);

    private readonly FileStream? _held;

    private OnlyWindow(FileStream? held, bool isSecond) => (_held, IsSecond) = (held, isSecond);

    /// <summary>Whether another window has this Eye already.</summary>
    public bool IsSecond { get; }

    /// <summary>
    /// Takes this Eye for this window. Where no file can be made it is never the second, since an Eye that two windows
    /// watch is better than one that nobody does.
    /// </summary>
    /// <param name="personsData">Where this person's programs keep their files, or none when that isn't known.</param>
    /// <param name="eye">Where the Eye answers.</param>
    public static OnlyWindow Take(string? personsData, Uri eye)
    {
        if (personsData is null || !Path.IsPathFullyQualified(personsData)) return new OnlyWindow(null, false);

        var folder = Path.Combine(personsData, "louis-agent Eye");
        try
        {
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"open-{NameOf(eye)}.lock");
            return new OnlyWindow(new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None),
                false);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return new OnlyWindow(null, failure.HResult == HeldByAnother);
        }
    }

    /// <summary>Lets go of the Eye, for the next window.</summary>
    public void Dispose() => _held?.Dispose();

    /// <summary>The Eye's address as a part of a file's name, the same for every name of this computer.</summary>
    private static string NameOf(Uri eye) =>
        $"{(eye.IsLoopback ? "here" : eye.DnsSafeHost.Replace(':', '-'))}-{eye.Port}";
}

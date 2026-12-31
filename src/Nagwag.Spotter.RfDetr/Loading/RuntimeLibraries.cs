using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Spotter.RfDetr.Loading;

/// <summary>
/// The runtime's libraries, loaded. Every one is loaded by us, by its full path, and our own code's imports are
/// answered with the one we loaded, so that no other copy on the computer is ever taken. A library is never unloaded,
/// since it has threads of its own. Its file stays held until this is let go, which a program does only when it ends.
/// </summary>
internal sealed class RuntimeLibraries : IDisposable
{
    /// <summary>The name our code's imports give the library that holds Intel's C interface.</summary>
    public const string CallsLibrary = "openvino_c";

    private readonly HeldRuntime _held;
    private readonly nint _calls;

    private RuntimeLibraries(HeldRuntime held, nint calls) => (_held, _calls) = (held, calls);

    /// <summary>
    /// Checks and holds the files of this folder, and only when all are right loads them in the order given, and sets
    /// what answers our imports.
    /// </summary>
    /// <exception cref="PinnedFileException">
    /// The files can't be had, as <see cref="HeldRuntime.HoldAsync"/> says, or one of them can't be loaded, or was
    /// loaded from another place.
    /// </exception>
    public static async Task<RuntimeLibraries> LoadAsync(
        string folder, IReadOnlyList<PinnedFile> pins, IRuntimeLoader loader, CancellationToken cancellationToken)
    {
        var held = await HeldRuntime.HoldAsync(folder, pins, loader, cancellationToken);
        try
        {
            var libraries = new RuntimeLibraries(held, LoadAll(held.Paths, loader));
            loader.AnswerImports(libraries.Answer);
            return libraries;
        }
        catch
        {
            held.Dispose();
            throw;
        }
    }

    /// <summary>Lets the files go. The libraries stay loaded.</summary>
    public void Dispose() => _held.Dispose();

    /// <summary>Loads each of them, and gives the one our imports name.</summary>
    private static nint LoadAll(IReadOnlyList<string> paths, IRuntimeLoader loader)
    {
        var calls = nint.Zero;
        foreach (var path in paths)
        {
            var library = LoadOne(path, loader);
            if (Path.GetFileNameWithoutExtension(path) == CallsLibrary)
                calls = library;
        }

        return calls;
    }

    /// <summary>Loads one, and refuses it when the system says it came from another file.</summary>
    private static nint LoadOne(string path, IRuntimeLoader loader)
    {
        var name = Path.GetFileName(path);
        try
        {
            var library = loader.Load(path);
            if (string.Equals(loader.PathOf(library), path, StringComparison.OrdinalIgnoreCase))
                return library;
        }
        catch (Exception failure) when (failure is DllNotFoundException or BadImageFormatException)
        {
            throw new PinnedFileException(PinnedFileFault.Unreadable, name);
        }

        throw new PinnedFileException(PinnedFileFault.OtherFile, name);
    }

    /// <summary>
    /// What one of our imports gets. Any other name is thrown at, never passed on, since the system would then search
    /// for it, and might find another copy.
    /// </summary>
    private nint Answer(string name) => name == CallsLibrary ? _calls : throw new DllNotFoundException(name);
}

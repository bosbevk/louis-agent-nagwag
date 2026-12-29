using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Spotter.RfDetr.Loading;

/// <summary>
/// The runtime's files, checked and held open, so that what is loaded is what was checked. Nothing is opened on a
/// computer they aren't made for.
/// </summary>
internal sealed class HeldRuntime : IDisposable
{
    private readonly HeldFiles _files;

    private HeldRuntime(HeldFiles files) => _files = files;

    /// <summary>The files' full paths, in the order they are to be loaded.</summary>
    public IReadOnlyList<string> Paths => _files.Paths;

    /// <summary>Checks and holds these files of this folder, which may hold nothing else.</summary>
    /// <exception cref="PinnedFileException">
    /// This computer is of another kind, or a file is missing, can't be read or is another one, or something else lies
    /// in the folder. None stays held.
    /// </exception>
    public static async Task<HeldRuntime> HoldAsync(
        string folder, IReadOnlyList<PinnedFile> pins, IRuntimeLoader loader, CancellationToken cancellationToken)
    {
        if (!loader.SuitsThisSystem)
            throw new PinnedFileException(PinnedFileFault.OtherSystem, fileName: null);

        return new HeldRuntime(await HeldFiles.HoldAsync(folder, pins, cancellationToken));
    }

    /// <summary>Lets every file go.</summary>
    public void Dispose() => _files.Dispose();
}

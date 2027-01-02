using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;

namespace Nagwag.Spotter.RfDetr;

/// <summary>
/// A runtime, loaded at most once in a program however many spotters are made: a library can't be unloaded, and what
/// answers its imports can be set only once. So the first folder it was loaded from is the one that stays.
/// </summary>
internal sealed class RuntimeOnce<TCalls>(
    IRuntimeLoader loader, RuntimeFiles files, Func<RuntimeLibraries, TCalls> callsOf) : IDisposable
    where TCalls : class
{
    private readonly SemaphoreSlim _turn = new(1, 1);
    private RuntimeLibraries? _libraries;
    private TCalls? _calls;

    /// <summary>The calls into the loaded runtime, loading it first when nothing has yet.</summary>
    /// <exception cref="PinnedFileException">The runtime's files can't be had. A later call tries again.</exception>
    public async Task<TCalls> LoadAsync(string folder, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            // Kept apart, so a start that fails after the loading doesn't have it all loaded again.
            _libraries ??= await RuntimeLibraries.LoadAsync(folder, files, loader, cancellationToken);
            return _calls ??= callsOf(_libraries);
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>Lets the runtime's files go, which only a test does.</summary>
    public void Dispose()
    {
        _libraries?.Dispose();
        _turn.Dispose();
    }
}

using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;
using Nagwag.Spotter.RfDetr.Native;

namespace Nagwag.Spotter.RfDetr;

/// <summary>
/// The runtime, loaded at most once in a program however many spotters are made: a library can't be unloaded, and what
/// answers our imports can be set only once. So the first folder it was loaded from is the one that stays.
/// </summary>
internal sealed class RuntimeOnce(
    IRuntimeLoader loader, Func<RuntimeLibraries, IOpenVinoCalls> callsOf, IReadOnlyList<PinnedFile> pins)
    : IDisposable
{
    private readonly SemaphoreSlim _turn = new(1, 1);
    private RuntimeLibraries? _libraries;
    private IOpenVinoCalls? _calls;

    /// <summary>The calls into the loaded runtime, loading it first when nothing has yet.</summary>
    /// <exception cref="PinnedFileException">The runtime's files can't be had. A later call tries again.</exception>
    public async Task<IOpenVinoCalls> LoadAsync(string folder, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            if (_calls is null)
            {
                _libraries = await RuntimeLibraries.LoadAsync(folder, pins, loader, cancellationToken);
                _calls = callsOf(_libraries);
            }

            return _calls;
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

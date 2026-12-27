using System.Runtime.InteropServices;

namespace Nagwag.Bench.Testing.Stops;

/// <summary>
/// Hears a person stop the program, with Ctrl+C or any other way a terminal has, for as long as the program runs. The
/// program isn't ended by it, so it can still say what the run came to.
/// </summary>
public sealed class PersonsStop : IDisposable
{
    private readonly CancellationTokenSource _asked = new();
    private readonly PosixSignalRegistration[] _heard;

    /// <summary>Hears every stop from here on.</summary>
    public PersonsStop() => _heard =
    [
        PosixSignalRegistration.Create(PosixSignal.SIGINT, OnStopped),
        PosixSignalRegistration.Create(PosixSignal.SIGQUIT, OnStopped),
        PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnStopped)
    ];

    /// <summary>Cancelled once they ask.</summary>
    public CancellationToken Token => _asked.Token;

    /// <summary>Hears no more.</summary>
    public void Dispose()
    {
        // Letting go of these waits for no stop already on its way here, which still cancels the source afterwards. So
        // the source is left as it is: with no timer and no wait handle it holds nothing to let go.
        foreach (var heard in _heard)
            heard.Dispose();
    }

    /// <summary>Passes the stop on, and keeps the system from ending the program itself.</summary>
    public void OnStopped(PosixSignalContext signal)
    {
        signal.Cancel = true;
        _asked.Cancel();
    }
}

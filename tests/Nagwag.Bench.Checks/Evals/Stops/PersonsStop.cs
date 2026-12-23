using System.Runtime.InteropServices;

namespace Nagwag.Bench.Checks.Evals.Stops;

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
        foreach (var heard in _heard)
            heard.Dispose();
        _asked.Dispose();
    }

    /// <summary>Passes the stop on, and keeps the system from ending the program itself.</summary>
    private void OnStopped(PosixSignalContext signal)
    {
        signal.Cancel = true;
        _asked.Cancel();
    }
}

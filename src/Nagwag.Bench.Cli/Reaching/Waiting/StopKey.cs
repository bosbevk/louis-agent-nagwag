using System.Runtime.InteropServices;

namespace Nagwag.Bench.Cli.Reaching.Waiting;

/// <summary>
/// Ctrl+C while the program waits: it stops the wait and lets the program end by itself, which ends its line to the
/// Eye. Once let go, Ctrl+C is what it was.
/// </summary>
internal sealed class StopKey : IDisposable
{
    private readonly CancellationTokenSource _pressed = new();
    private readonly PosixSignalRegistration _listening;

    public StopKey() => _listening = PosixSignalRegistration.Create(PosixSignal.SIGINT, pressed =>
    {
        pressed.Cancel = true;
        _pressed.Cancel();
    });

    /// <summary>Cancelled once the key is pressed.</summary>
    public CancellationToken Pressed => _pressed.Token;

    /// <summary>Stops listening for the key.</summary>
    public void Dispose()
    {
        _listening.Dispose();
        _pressed.Dispose();
    }
}

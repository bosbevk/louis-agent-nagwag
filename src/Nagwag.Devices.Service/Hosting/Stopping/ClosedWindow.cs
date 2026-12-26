using System.Runtime.InteropServices;

namespace Nagwag.Devices.Service.Hosting.Stopping;

/// <summary>
/// Listens for the service's window being closed, or its SSH line lost, and asks the service to stop as Ctrl+C does.
/// No protection may lean on it, since a service can always end without a word.
/// </summary>
internal sealed class ClosedWindow : IDisposable
{
    private readonly PosixSignalRegistration? _listening;

    /// <summary>Listens from now on, until it is let go; on Windows it does nothing.</summary>
    public ClosedWindow(IHostApplicationLifetime lifetime)
    {
        // Windows ends a program soon after its window closes, whatever the program answers, so there a stop would be
        // cut off halfway.
        if (OperatingSystem.IsWindows())
            return;

        _listening = PosixSignalRegistration.Create(PosixSignal.SIGHUP, closed =>
        {
            // Without this the signal itself ends the program, before the stop has begun.
            closed.Cancel = true;
            lifetime.StopApplication();
        });
    }

    /// <summary>Stops listening.</summary>
    public void Dispose() => _listening?.Dispose();
}

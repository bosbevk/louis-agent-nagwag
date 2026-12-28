using System.Net;
using System.Net.Sockets;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;

/// <summary>
/// A proxy on this computer that passes nothing on: it counts who comes and hangs up at once, so a program that goes
/// by it is told that nobody answers.
/// </summary>
internal sealed class ProxyStandIn : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private int _callers;

    /// <summary>One that listens on a free port.</summary>
    public ProxyStandIn()
    {
        _listener.Start();
        Address = $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";
        _ = HangUpAsync();
    }

    /// <summary>Where it listens.</summary>
    public string Address { get; }

    /// <summary>How many came to it.</summary>
    public int Callers => Volatile.Read(ref _callers);

    /// <inheritdoc />
    public void Dispose() => _listener.Dispose();

    /// <summary>Counts and closes each connection until it is closed itself.</summary>
    private async Task HangUpAsync()
    {
        try
        {
            while (true)
            {
                using var caller = await _listener.AcceptTcpClientAsync();
                Interlocked.Increment(ref _callers);
            }
        }
        catch (Exception closed) when (closed is SocketException or ObjectDisposedException)
        {
        }
    }
}

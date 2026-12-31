using System.Net;
using System.Net.Sockets;

namespace Nagwag.Bench.Testing.Eye.Ports;

/// <summary>A port nothing on this computer listens on, for an Eye that mustn't stand in a real one's way.</summary>
public static class FreePort
{
    /// <summary>One the system picks now. Another program could still take it before the Eye does.</summary>
    public static int Find()
    {
        using var asked = new TcpListener(IPAddress.Loopback, 0);
        asked.Start();
        return ((IPEndPoint)asked.LocalEndpoint).Port;
    }
}

using System.Net;
using System.Net.Sockets;

namespace Nagwag.Bench.Cli.Reaching;

/// <summary>Whether something answers on an address of this computer.</summary>
internal static class LoopbackPort
{
    /// <summary>
    /// How long one look takes at most. A port that is listened on answers at once, and Windows takes seconds to say
    /// that one isn't.
    /// </summary>
    private static readonly TimeSpan OneLook = TimeSpan.FromMilliseconds(500);

    /// <summary>Whether something takes a connection there now. Nothing is sent to it.</summary>
    public static async Task<bool> AnswersAsync(Uri address, CancellationToken cancellationToken)
    {
        // The name may stand for either of the computer's own two addresses.
        IPAddress[] tried = address.HostNameType == UriHostNameType.Dns
            ? [IPAddress.Loopback, IPAddress.IPv6Loopback]
            : [IPAddress.Parse(address.DnsSafeHost)];
        var answers = await Task.WhenAll(tried.Select(one => TakesAsync(one, address.Port, cancellationToken)));
        cancellationToken.ThrowIfCancellationRequested();
        return answers.Contains(true);
    }

    private static async Task<bool> TakesAsync(IPAddress address, int port, CancellationToken cancellationToken)
    {
        using var client = new TcpClient(address.AddressFamily);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(OneLook);
        try
        {
            await client.ConnectAsync(address, port, limit.Token);
            return true;
        }
        catch (Exception nobody) when (nobody is SocketException or OperationCanceledException)
        {
            return false;
        }
    }
}

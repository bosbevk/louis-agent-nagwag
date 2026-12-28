using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Nagwag.Bench.ScriptedSsh;

/// <summary>
/// Ssh as the host name asks: <c>opens</c> listens on the port it is to forward and tells each caller its process id,
/// <c>hangs</c> never does, and the others say what ssh says when it gives up, and end.
/// </summary>
internal static class PlayedSsh
{
    /// <summary>What ssh writes, by the host that asks for it, with a colour code that must reach no screen.</summary>
    private static readonly Dictionary<string, string> Complaints = new()
    {
        ["refuses-the-key"] = "nagwag-eye@refuses-the-key: Permission denied (publickey,password).",
        ["unknown-host"] = "No ED25519 host key is known for unknown-host.\r\nHost key verification failed.",
        ["port-taken"] = "bind [127.0.0.1]:1: Address already in use\r\nCould not request local forwarding.",
        ["away"] = "\u001b[31mssh: connect to host away port 22: Connection timed out\u001b[0m"
    };

    /// <summary>Plays it, and gives the exit code ssh ends with when it gives up.</summary>
    public static async Task<int> PlayAsync(string[] args)
    {
        var host = args[^1][(args[^1].IndexOf('@') + 1)..];
        if (Complaints.TryGetValue(host, out var complaint))
        {
            await Console.Error.WriteLineAsync(complaint);
            return 255;
        }

        if (host == "hangs") await Task.Delay(Timeout.Infinite);

        // As ssh takes it: -L address:port:address:port.
        var forward = args[Array.IndexOf(args, "-L") + 1].Split(':');
        await AnswerAsync(int.Parse(forward[1]));
        return 0;
    }

    /// <summary>Listens there until it is killed, and tells each caller which process this is.</summary>
    private static async Task AnswerAsync(int port)
    {
        using var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
        var who = Encoding.ASCII.GetBytes($"{Environment.ProcessId}\n");
        while (true)
        {
            using var caller = await listener.AcceptTcpClientAsync();
            try
            {
                await caller.GetStream().WriteAsync(who);
            }
            catch (IOException)
            {
                // A caller that only looked whether something answers is gone already.
            }
        }
    }
}

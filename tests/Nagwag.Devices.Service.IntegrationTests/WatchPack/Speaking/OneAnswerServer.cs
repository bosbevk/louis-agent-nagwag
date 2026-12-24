using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Nagwag.Devices.Service.IntegrationTests.WatchPack.Speaking;

/// <summary>
/// A web server that only this computer can reach. It takes one request whole, sends back the bytes it was given and
/// hangs up.
/// </summary>
internal sealed class OneAnswerServer : IAsyncDisposable
{
    /// <summary>The header that says how many bytes of the request follow its headers.</summary>
    private const string LengthHeader = "Content-Length:";

    private readonly byte[] _answer;
    private readonly CancellationTokenSource _stop = new();
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly Task _serving;

    /// <summary>Starts to listen, on a port this computer picks, and answers with these bytes.</summary>
    public OneAnswerServer(byte[] answer)
    {
        _answer = answer;
        _listener.Start();
        Address = new Uri($"http://{_listener.LocalEndpoint}/v1");
        _serving = ServeAsync(_stop.Token);
    }

    /// <summary>Where it listens.</summary>
    public Uri Address { get; }

    /// <summary>The request it got, its headers and its body, or none when nobody came.</summary>
    public string? Asked { get; private set; }

    /// <summary>Stops listening, whether or not anybody came.</summary>
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Dispose();

        // Nobody may have come, and then the wait for them ends as cancelled. That is no fault.
        await _serving.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
    }

    /// <summary>Waits for one caller, hears it out, and answers.</summary>
    private async Task ServeAsync(CancellationToken cancellationToken)
    {
        using var caller = await _listener.AcceptTcpClientAsync(cancellationToken);
        await using var line = caller.GetStream();

        // Heard to its last byte first: hanging up on bytes nobody read can throw away the answer on its way.
        Asked = await ReadRequestAsync(line, cancellationToken);
        await line.WriteAsync(_answer, cancellationToken);
    }

    /// <summary>Reads one request to the end of its body, as text with one letter for each byte.</summary>
    private static async Task<string> ReadRequestAsync(Stream line, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(line, Encoding.Latin1, leaveOpen: true);
        var asked = new StringBuilder();
        var bodyBytes = 0;

        // The headers end at the first blank line.
        while (await reader.ReadLineAsync(cancellationToken) is { Length: > 0 } header)
        {
            asked.AppendLine(header);
            if (header.StartsWith(LengthHeader, StringComparison.OrdinalIgnoreCase))
                bodyBytes = int.Parse(header[LengthHeader.Length..], CultureInfo.InvariantCulture);
        }

        var body = new char[bodyBytes];
        await reader.ReadBlockAsync(body, cancellationToken);
        return asked.Append(body).ToString();
    }
}

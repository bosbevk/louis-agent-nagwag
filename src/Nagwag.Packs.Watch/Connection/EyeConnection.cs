using ModelContextProtocol.Client;

namespace Nagwag.Packs.Watch.Connection;

/// <summary>
/// One connection to an Eye, for whatever has to ask it something beside the agent's own tools. It goes to the address
/// it is given and nowhere else, and whoever opens it says how much a reply may hold and how long one may take.
/// </summary>
public sealed class EyeConnection : IAsyncDisposable
{
    private readonly HttpClient _http;

    /// <summary>A connection that is open. It closes the web client under it when it is let go.</summary>
    private EyeConnection(HttpClient http, McpClient client)
    {
        _http = http;
        Client = client;
    }

    /// <summary>What asks the Eye for its resources and its tools.</summary>
    public McpClient Client { get; }

    /// <summary>
    /// Opens a connection to the Eye at this address. No reply on it may hold more bytes than this, or take longer.
    /// </summary>
    public static async Task<EyeConnection> OpenAsync(Uri address, int replyBytes, TimeSpan patience,
        CancellationToken cancellationToken)
    {
        // An Eye that sends the caller on to another address is not followed there, and no proxy hears what is asked.
        var sockets = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseProxy = false
        };
        var http = new HttpClient(new CappedReplyHandler(replyBytes, sockets));
        try
        {
            http.Timeout = patience;
            var eye = new HttpClientTransportOptions
            {
                Endpoint = address,
                TransportMode = HttpTransportMode.StreamableHttp,
                EnableStandaloneGetStream = false
            };
            var transport = new HttpClientTransport(eye, http);
            var client = await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);
            return new EyeConnection(http, client);
        }
        catch
        {
            // Nobody gets a connection to close, so it is closed here.
            http.Dispose();
            throw;
        }
    }

    /// <summary>Ends the talk with the Eye and closes the connection.</summary>
    public async ValueTask DisposeAsync()
    {
        using (_http)
            await Client.DisposeAsync();
    }
}

using System.IO.Pipelines;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Nagwag.Devices.Service.Tests;

/// <summary>
/// A real MCP server offering the tools it is given, and a real MCP client talking to it, joined in memory. A test
/// lists and calls tools as the brain will, with no network and no process.
/// </summary>
internal sealed class InMemoryMcp : IAsyncDisposable
{
    private readonly McpServer _server;
    private readonly Task _serving;
    private readonly CancellationTokenSource _stop;

    /// <summary>Keeps the server running while the client talks to it.</summary>
    private InMemoryMcp(McpServer server, Task serving, CancellationTokenSource stop, McpClient client)
    {
        _server = server;
        _serving = serving;
        _stop = stop;
        Client = client;
    }

    /// <summary>The client, connected and past MCP's handshake.</summary>
    public McpClient Client { get; }

    /// <summary>Starts a server with these tools, and connects a client to it.</summary>
    public static Task<InMemoryMcp> StartAsync(IEnumerable<McpServerTool> tools) => StartAsync(tools, []);

    /// <summary>
    /// Starts a server with these tools and resources, and connects a client to it, with the client's own options
    /// when a test sets them, such as the protocol version it asks for, the request filters a test adds, and the
    /// loggers a test reads the server's own lines from.
    /// </summary>
    public static async Task<InMemoryMcp> StartAsync(
        IEnumerable<McpServerTool> tools,
        IEnumerable<McpServerResource> resources,
        McpClientOptions? client = null,
        Action<McpRequestFilters>? filters = null,
        ILoggerFactory? logs = null)
    {
        // Two one-way pipes: what the client writes, the server reads, and the other way round.
        var toServer = new Pipe();
        var toClient = new Pipe();

        var options = new McpServerOptions { ToolCollection = [] };
        foreach (var tool in tools)
            options.ToolCollection.Add(tool);

        // A server is given resources only when a test has some, so a server with none declares none.
        var served = resources.ToList();
        if (served.Count > 0)
            options.ResourceCollection = [.. served];
        filters?.Invoke(options.Filters.Request);

        var serverTransport = new StreamServerTransport(toServer.Reader.AsStream(), toClient.Writer.AsStream());
        var server = McpServer.Create(serverTransport, options, logs);
        var stop = new CancellationTokenSource();
        var serving = server.RunAsync(stop.Token);

        var clientTransport = new StreamClientTransport(toServer.Writer.AsStream(), toClient.Reader.AsStream());
        var connected = await McpClient.CreateAsync(clientTransport, client);

        return new InMemoryMcp(server, serving, stop, connected);
    }

    /// <summary>Closes the client, then stops the server and waits for it to finish.</summary>
    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync();

        await _stop.CancelAsync();
        try
        {
            await _serving;
        }
        // Stopping the server is how a test ends, so its cancellation is no failure.
        catch (OperationCanceledException)
        {
        }

        await _server.DisposeAsync();
        _stop.Dispose();
    }
}

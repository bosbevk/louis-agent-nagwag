using Microsoft.AspNetCore.TestHost;
using ModelContextProtocol.Client;

namespace Nagwag.Devices.Service.Tests;

/// <summary>
/// The program itself, put together as it runs, started on a test server and asked for its tools at /mcp. The test
/// server opens no socket, so this proves the route, not the address the program listens on.
/// </summary>
public class ProgramTests
{
    private const string SetPan = "camera_set_pan";

    /// <summary>The program serves MCP at /mcp, and its list names the camera's pan tool.</summary>
    [Test]
    public async Task TheProgram_ServesMcpAtMcp_AndListsSetPan()
    {
        // The program as it runs, but on a test server in memory.
        await using var app = Program.Build([], web => web.UseTestServer());
        await app.StartAsync();

        // A client that speaks Streamable HTTP to /mcp, through the test server's own handler.
        var server = app.GetTestServer();
        var endpoint = new Uri(server.BaseAddress, "/mcp");
        var http = new HttpClientTransportOptions
        {
            Endpoint = endpoint,
            TransportMode = HttpTransportMode.StreamableHttp
        };
        var transport = new HttpClientTransport(http, server.CreateClient(), loggerFactory: null, ownsHttpClient: true);
        await using var client = await McpClient.CreateAsync(transport);

        var tools = await client.ListToolsAsync();

        Assert.That(tools.Select(tool => tool.Name), Does.Contain(SetPan));
    }
}

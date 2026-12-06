using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The device service as its builder makes it, served in memory on a test server, with an MCP client talking to it
/// over Streamable HTTP at /mcp. No socket is opened.
/// </summary>
internal sealed class InMemoryDeviceService : IAsyncDisposable
{
    /// <summary>The two addresses the program binds, which the test server is told it stands for.</summary>
    public static readonly string[] LoopbackAddresses = ["http://127.0.0.1:5100", "http://[::1]:5100"];

    private readonly DeviceService _service;

    /// <summary>Keeps the service running while the client talks to it.</summary>
    private InMemoryDeviceService(DeviceService service, TestServer server, McpClient client)
    {
        _service = service;
        Server = server;
        Client = client;
    }

    /// <summary>The test server the service runs on, for a request whose every header the test sets.</summary>
    public TestServer Server { get; }

    /// <summary>The client, connected to the service's /mcp.</summary>
    public McpClient Client { get; }

    /// <summary>Builds the service for this camera and these arguments, serves it in memory, and connects.</summary>
    public static async Task<InMemoryDeviceService> StartAsync(ICameraPan camera, params string[] args)
    {
        var service = DeviceServiceBuilder.Create(args)
            .WithCamera(camera)
            .WithWebHost(web => web.UseTestServer())
            .Build();

        // The test server opens no socket and reports no address, and the service refuses to start on none. So it is
        // told, here in plain sight, the two loopback addresses it stands in for. That the program really binds only
        // those is proved on Kestrel, in DeviceServiceTests.
        var server = (TestServer)service.Services.GetRequiredService<IServer>();
        var addresses = new ServerAddressesFeature();
        foreach (var address in LoopbackAddresses)
            addresses.Addresses.Add(address);
        server.Features.Set<IServerAddressesFeature>(addresses);
        await service.StartAsync();

        var endpoint = new Uri(server.BaseAddress, "/mcp");
        var http = new HttpClientTransportOptions
        {
            Endpoint = endpoint,
            TransportMode = HttpTransportMode.StreamableHttp
        };
        var transport = new HttpClientTransport(http, server.CreateClient(), loggerFactory: null, ownsHttpClient: true);
        var client = await McpClient.CreateAsync(transport);

        return new InMemoryDeviceService(service, server, client);
    }

    /// <summary>Closes the client, then stops the service.</summary>
    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync();
        await _service.DisposeAsync();
    }
}

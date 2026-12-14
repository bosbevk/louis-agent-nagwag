using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Health;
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

    /// <summary>The service's own parts, as its container holds them.</summary>
    public IServiceProvider Services => _service.Services;

    /// <summary>The service's own start and stop, as the host tells them.</summary>
    public IHostApplicationLifetime Lifetime => Services.GetRequiredService<IHostApplicationLifetime>();

    /// <summary>
    /// Builds a complete camera around this one, with these arguments, serves it in memory, and connects.
    /// </summary>
    public static Task<InMemoryDeviceService> StartAsync(ICamera camera, params string[] args) =>
        StartAsync(parts => CompleteCamera.Give(parts, camera), args);

    /// <summary>
    /// Builds the service with the parts this gives it and these arguments, serves it in memory, and connects.
    /// </summary>
    public static async Task<InMemoryDeviceService> StartAsync(
        Func<DeviceServiceBuilder, DeviceServiceBuilder> giveParts, params string[] args)
    {
        var service = giveParts(DeviceServiceBuilder.Create(DeviceProfile.Camera, CompleteCamera.Arguments(args)))
            .WithWebHost(web => web.UseTestServer())
            .Build();
        var server = TellAddresses(service, LoopbackAddresses);
        await service.StartAsync();

        var client = await ConnectAsync(server);
        return new InMemoryDeviceService(service, server, client);
    }

    /// <summary>A client connected to the /mcp of the service on this test server, over Streamable HTTP.</summary>
    public static async Task<McpClient> ConnectAsync(TestServer server)
    {
        var endpoint = new Uri(server.BaseAddress, "/mcp");
        var http = new HttpClientTransportOptions
        {
            Endpoint = endpoint,
            TransportMode = HttpTransportMode.StreamableHttp
        };
        var transport = new HttpClientTransport(http, server.CreateClient(), loggerFactory: null, ownsHttpClient: true);
        return await McpClient.CreateAsync(transport);
    }

    /// <summary>The test server under a service built for it, told these addresses before the service starts.</summary>
    public static TestServer TellAddresses(DeviceService service, IEnumerable<string> addresses)
    {
        // The test server opens no socket and reports no address, and the service refuses to start on none. So it is
        // told, here in plain sight, the addresses it stands in for. That the program really binds only the two
        // loopback ones is proved on Kestrel, in the integration tests' KestrelTests.
        var server = (TestServer)service.Services.GetRequiredService<IServer>();
        var told = new ServerAddressesFeature();
        foreach (var address in addresses)
            told.Addresses.Add(address);
        server.Features.Set<IServerAddressesFeature>(told);
        return server;
    }

    /// <summary>Closes the client, then stops the service.</summary>
    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync();
        await _service.DisposeAsync();
    }
}

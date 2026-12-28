using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The device host as its builder makes it, served in memory on a test server, with an MCP client talking to it
/// over Streamable HTTP at /mcp. No socket is opened.
/// </summary>
internal sealed class InMemoryDeviceHost : IAsyncDisposable
{
    /// <summary>The two addresses the program binds, which the test server is told it stands for.</summary>
    public static readonly string[] LoopbackAddresses = ["http://127.0.0.1:5100", "http://[::1]:5100"];

    private readonly DeviceHost _service;

    /// <summary>Keeps the service running while the client talks to it.</summary>
    private InMemoryDeviceHost(DeviceHost service, TestServer server, McpClient client)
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
    public static Task<InMemoryDeviceHost> StartAsync(ICamera camera, params string[] args) =>
        StartAsync(parts => CompleteCamera.Give(parts, camera), args);

    /// <summary>
    /// Builds a service that turns, with the parts this gives it and these arguments, serves it in memory, and
    /// connects.
    /// </summary>
    public static Task<InMemoryDeviceHost> StartAsync(
        Func<DeviceHostBuilder, DeviceHostBuilder> giveParts, params string[] args) =>
        StartAsync(DeviceProfile.Camera, giveParts, args);

    /// <summary>The same for a device of this kind, such as one without motors.</summary>
    public static async Task<InMemoryDeviceHost> StartAsync(
        DeviceProfile profile, Func<DeviceHostBuilder, DeviceHostBuilder> giveParts, params string[] args)
    {
        var given = giveParts(DeviceHostBuilder.Create(profile, CompleteCamera.Arguments(args)));
        var service = CompleteCamera.BesideAPretendPi(given)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        var server = TellAddresses(service, LoopbackAddresses);
        await service.StartAsync();

        var client = await ConnectAsync(server);
        return new InMemoryDeviceHost(service, server, client);
    }

    /// <summary>
    /// All that was said as this service refused to be built or to start, or nothing when it started and then stopped
    /// clean: a refusal may come more than once, or inside another.
    /// </summary>
    public static async Task<string> RefusalOfAStartAsync(DeviceHostBuilder builder)
    {
        var patience = TimeSpan.FromSeconds(10);
        try
        {
            await using var service = builder.WithWebHost(web => web.UseTestServer()).Build();
            TellAddresses(service, LoopbackAddresses);
            var started = service.Services.GetRequiredService<StartupSignal>()
                .WaitUntilOpenAsync(CancellationToken.None);

            // A refused start ends the run by itself; one that opens is asked to stop, so nothing outlives the test.
            var running = service.RunAsync();
            await Task.WhenAny(started, running).WaitAsync(patience);
            service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
            await running.WaitAsync(patience);
            return "";
        }
        catch (Exception refused)
        {
            return refused.ToString();
        }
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
    public static TestServer TellAddresses(DeviceHost service, IEnumerable<string> addresses)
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

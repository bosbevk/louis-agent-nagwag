using System.Net;
using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Tests.Tools;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The device service as it runs. In memory, it serves MCP at /mcp, a cancelled HTTP call reaches the camera, and a
/// server that can't tell its addresses is refused. On Kestrel, on real loopback sockets, it listens on 127.0.0.1 and
/// [::1] only, and stops when it finds itself listening anywhere else.
/// </summary>
[NonParallelizable]
public class DeviceServiceTests
{
    /// <summary>How long a test waits for what the server does on its own, such as a cancellation arriving.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The service serves MCP at /mcp, and its list names the camera's pan tool.</summary>
    [Test]
    public async Task TheService_ServesMcpAtMcp_AndListsSetPan()
    {
        await using var device = await InMemoryDeviceService.StartAsync(new PretendCamera());

        var tools = await device.Client.ListToolsAsync();

        Assert.That(tools.Select(tool => tool.Name), Does.Contain("camera_set_pan"));
    }

    /// <summary>
    /// The service takes a picture and serves it back: the link carries the device's id from its settings, and
    /// reading it answers the picture the camera took.
    /// </summary>
    [Test]
    public async Task TheService_ServesAPicture_AtAnAddressWithItsDeviceId()
    {
        var camera = new ReusingCamera(32);
        await using var device = await InMemoryDeviceService.StartAsync(camera, "--Device:Id=gate-camera");

        var taken = await device.Client.CallToolAsync("camera_capture_frame").AsTask().WaitAsync(Patience);
        var link = taken.Content.OfType<ResourceLinkBlock>().Single();
        var read = await device.Client.ReadResourceAsync(link.Uri);

        Assert.That(link.Uri, Does.StartWith("nagwag://camera/gate-camera/frames/"));
        Assert.That(((BlobResourceContents)read.Contents.Single()).DecodedData.ToArray(),
            Is.EqualTo(camera.Picture(1)));
    }

    /// <summary>A server that tells no address proves nothing, so the service stops rather than run unseen.</summary>
    [Test]
    public async Task AServerWithNoAddressToCheck_IsStopped()
    {
        await using var service = DeviceServiceBuilder.Create([])
            .WithCamera(new PretendCamera())
            .WithWebHost(web => web.UseTestServer())
            .Build();

        var refused = await CaughtAsync(service.StartAsync());

        Assert.That(refused?.Message, Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoAddressToCheck)));
    }

    /// <summary>
    /// A caller who gives up as the service finishes starting can't cut a refusal short: work inside the service is
    /// still given its time to stop, and the service still says why it stopped.
    /// </summary>
    [Test]
    public async Task ARefusal_StopsTheService_EvenWhenTheCallerCancels()
    {
        var work = new StoppingWork(token => token.ThrowIfCancellationRequested());
        await using var service = ServiceWith(work);
        using var cancel = new CancellationTokenSource();
        var lifetime = service.Services.GetRequiredService<IHostApplicationLifetime>();

        // The caller cancels the moment the server has started, before the service reads back its addresses.
        lifetime.ApplicationStarted.Register(cancel.Cancel);
        var refused = await CaughtAsync(service.StartAsync(cancel.Token));

        Assert.Multiple(() =>
        {
            Assert.That(refused, Is.InstanceOf<InvalidOperationException>());
            Assert.That(refused?.Message,
                Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoAddressToCheck)));
            Assert.That(lifetime.ApplicationStopped.IsCancellationRequested, Is.True);
        });
    }

    /// <summary>
    /// When stopping fails, the refusal is still what the caller hears, with the failure to stop beneath it, so a
    /// refused service is never taken for one that only failed to stop.
    /// </summary>
    [Test]
    public async Task ARefusalWhoseStopFails_StillSaysWhy_WithTheFailureBeneath()
    {
        var work = new StoppingWork(_ => throw new TimeoutException());
        await using var service = ServiceWith(work);

        var refused = await CaughtAsync(service.StartAsync());

        Assert.Multiple(() =>
        {
            Assert.That(refused?.Message,
                Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoAddressToCheck)));
            Assert.That(refused?.InnerException, Is.InstanceOf<TimeoutException>());
        });
    }

    /// <summary>A pan cancelled on the client over HTTP reaches the camera, which stops where it got to.</summary>
    [Test]
    public async Task APanCancelledOverHttp_StopsTheCamera_WhereItReached()
    {
        var camera = new HeldCamera(stopsAt: 12);
        await using var device = await InMemoryDeviceService.StartAsync(camera);
        using var cancel = new CancellationTokenSource();
        var arguments = new Dictionary<string, object?> { ["degrees"] = 30 };
        var pan = device.Client.CallToolAsync("camera_set_pan", arguments, cancellationToken: cancel.Token).AsTask();
        await camera.Turning.WaitAsync(Patience);

        await cancel.CancelAsync();
        var thrown = await CaughtAsync(pan.WaitAsync(Patience));
        await camera.Cancelled.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.InstanceOf<OperationCanceledException>());
            Assert.That(camera.Degrees, Is.EqualTo(12));
        });
    }

    /// <summary>On Kestrel, the service listens on the two loopback addresses and nowhere else.</summary>
    [Test]
    public async Task OnKestrel_TheServiceListensOnLoopbackOnly()
    {
        await using var service = DeviceServiceBuilder.Create([]).WithCamera(new PretendCamera()).Build();

        await service.StartAsync();

        var addresses = service.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        Assert.That(addresses.Addresses, Is.EquivalentTo(InMemoryDeviceService.LoopbackAddresses));
    }

    /// <summary>
    /// On Kestrel, an address beyond the two, added in code where no setting check sees it, stops the service and is
    /// named. It is 127.0.0.2, which opens nothing to the network but is not one of the two the program allows.
    /// </summary>
    [Test]
    public async Task OnKestrel_AnAddressBeyondTheTwo_StopsTheService_NamingIt()
    {
        await using var service = DeviceServiceBuilder.Create([])
            .WithCamera(new PretendCamera())
            .WithWebHost(web => web.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Parse("127.0.0.2"), 5101)))
            .Build();
        var notLoopback = new AddressNotLoopbackHoles("http://127.0.0.2:5101");

        var refused = await CaughtAsync(service.StartAsync());

        Assert.That(refused?.Message,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.AddressNotLoopback, notLoopback)));
    }

    /// <summary>
    /// The service in memory with this work running inside it, and no address told, so it is refused as it starts.
    /// </summary>
    private static DeviceService ServiceWith(StoppingWork work) =>
        DeviceServiceBuilder.Create([])
            .WithCamera(new PretendCamera())
            .WithWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services => services.AddSingleton<IHostedService>(work)))
            .Build();

    /// <summary>What a call threw, or nothing when it finished.</summary>
    private static async Task<Exception?> CaughtAsync(Task call)
    {
        try
        {
            await call;
            return null;
        }
        catch (Exception thrown)
        {
            return thrown;
        }
    }
}

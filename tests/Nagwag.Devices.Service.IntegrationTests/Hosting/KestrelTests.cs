using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// The device service on Kestrel, on real loopback sockets: it listens on 127.0.0.1 and [::1] only, at 5100 or the port
/// its settings name, and stops when it finds itself listening anywhere else or can't have its port.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class KestrelTests
{
    /// <summary>Another port a person might set, one no other test uses.</summary>
    private const int AnotherPort = 5123;

    /// <summary>How long a start that can't have its port may take to say so.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The setting that names the other port, as the command line gives it.</summary>
    private static readonly string OnAnotherPort = $"--Connection:Port={AnotherPort}";

    /// <summary>On Kestrel, the service listens on the two loopback addresses and nowhere else.</summary>
    [Test]
    public async Task OnKestrel_TheServiceListensOnLoopbackOnly()
    {
        await using var service = RealCamera.Create(new PretendCamera()).Build();

        await service.StartAsync();

        Assert.That(AddressesOf(service), Is.EquivalentTo(RealCamera.LoopbackAddresses));
    }

    /// <summary>
    /// With another port set, the service leaves 5100 alone and listens on that port, on the two loopback addresses
    /// and nowhere else, by its own word and by the computer's.
    /// </summary>
    [Test]
    public async Task Host_WithAnotherPort_ListensOnLoopbackAlone()
    {
        var before = ListenersOn(5100);
        await using var service = RealCamera.Create(new PretendCamera(), OnAnotherPort).Build();

        await service.StartAsync();

        Assert.Multiple(() =>
        {
            Assert.That(AddressesOf(service),
                Is.EquivalentTo(new[] { $"http://127.0.0.1:{AnotherPort}", $"http://[::1]:{AnotherPort}" }));
            Assert.That(ListenersOn(AnotherPort),
                Is.EquivalentTo(new[] { IPAddress.Loopback, IPAddress.IPv6Loopback }));
            Assert.That(ListenersOn(5100), Is.EquivalentTo(before));
        });
    }

    /// <summary>
    /// A port outside its range is refused in the setting's own words as the server is made, before anything listens.
    /// </summary>
    [Test]
    public void Host_WithAPortItMayNotHave_StopsBeforeItListens()
    {
        var builder = RealCamera.Create(new PretendCamera(), "--Connection:Port=1023");

        var refused = Assert.Catch(() => builder.Build());

        Assert.Multiple(() =>
        {
            Assert.That(refused?.Message,
                Is.EqualTo("Connection:Port is outside its range: it may be from 1024 to 65535."));
            Assert.That(ListenersOn(1023), Is.Empty);
        });
    }

    /// <summary>
    /// A port something else already has, on either loopback address, stops the start, which says the address and lets
    /// the other one go again.
    /// </summary>
    [TestCase("127.0.0.1", "http://127.0.0.1:5123")]
    [TestCase("::1", "http://[::1]:5123")]
    public async Task Host_WithAPortAlreadyInUse_StopsAndSaysWhich(string address, string named)
    {
        var theirs = IPAddress.Parse(address);
        using var taken = new TcpListener(theirs, AnotherPort);
        taken.Start();
        await using var service = RealCamera.Create(new PretendCamera(), OnAnotherPort).Build();

        var refused = await CaughtAsync(service.StartAsync().WaitAsync(Patience));

        Assert.Multiple(() =>
        {
            Assert.That(refused, Is.TypeOf<IOException>());
            Assert.That(refused?.Message, Does.Contain($"{named}: address already in use"));
            Assert.That(ListenersOn(AnotherPort), Is.EqualTo(new[] { theirs }));
        });
    }

    /// <summary>
    /// On Kestrel, an address beyond the two, added in code where no setting check sees it, stops the service and is
    /// named, whatever the port. It is 127.0.0.2, which opens nothing to the network but is not one of the two the
    /// program allows.
    /// </summary>
    [Test]
    public async Task OnKestrel_AnAddressBeyondTheTwo_StopsTheService_NamingIt([Values(5100, AnotherPort)] int port)
    {
        await using var service = RealCamera.Create(new PretendCamera(), $"--Connection:Port={port}")
            .WithWebHost(web => web.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Parse("127.0.0.2"), 5101)))
            .Build();
        var notLoopback = new AddressNotLoopbackHoles("http://127.0.0.2:5101");

        var refused = await CaughtAsync(service.StartAsync());

        Assert.That(refused?.Message,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.AddressNotLoopback, notLoopback)));
    }

    /// <summary>The addresses the service's server says it listens on.</summary>
    private static ICollection<string> AddressesOf(DeviceHost service) =>
        service.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;

    /// <summary>The addresses this computer itself says something listens on at this port.</summary>
    private static List<IPAddress> ListenersOn(int port) =>
    [
        .. IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners()
            .Where(listener => listener.Port == port)
            .Select(listener => listener.Address)
    ];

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

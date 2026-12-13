using System.Net;
using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.IntegrationTests.Hosting;

/// <summary>
/// The device service on Kestrel, on real loopback sockets: it listens on 127.0.0.1 and [::1] only, and stops when it
/// finds itself listening anywhere else.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class KestrelTests
{
    /// <summary>On Kestrel, the service listens on the two loopback addresses and nowhere else.</summary>
    [Test]
    public async Task OnKestrel_TheServiceListensOnLoopbackOnly()
    {
        await using var service = RealCamera.Create(new PretendCamera()).Build();

        await service.StartAsync();

        var addresses = service.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        Assert.That(addresses.Addresses, Is.EquivalentTo(RealCamera.LoopbackAddresses));
    }

    /// <summary>
    /// On Kestrel, an address beyond the two, added in code where no setting check sees it, stops the service and is
    /// named. It is 127.0.0.2, which opens nothing to the network but is not one of the two the program allows.
    /// </summary>
    [Test]
    public async Task OnKestrel_AnAddressBeyondTheTwo_StopsTheService_NamingIt()
    {
        await using var service = RealCamera.Create(new PretendCamera())
            .WithWebHost(web => web.ConfigureKestrel(kestrel => kestrel.Listen(IPAddress.Parse("127.0.0.2"), 5101)))
            .Build();
        var notLoopback = new AddressNotLoopbackHoles("http://127.0.0.2:5101");

        var refused = await CaughtAsync(service.StartAsync());

        Assert.That(refused?.Message,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.AddressNotLoopback, notLoopback)));
    }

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

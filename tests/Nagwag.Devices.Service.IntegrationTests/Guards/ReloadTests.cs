using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.IntegrationTests.Hosting;

namespace Nagwag.Devices.Service.IntegrationTests.Guards;

/// <summary>
/// The device service on Kestrel, on real loopback sockets, while its settings file changes under it: an address or a
/// port written into the file while it runs is never bound, so it still listens on 127.0.0.1 and [::1] alone.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class ReloadTests
{
    /// <summary>The endpoint written in while the service runs: on this machine, but not one of the two.</summary>
    private static readonly IPEndPoint Sneaky = new(IPAddress.Parse("127.0.0.2"), 5102);

    /// <summary>The service's own address, on the port written in while it runs.</summary>
    private static readonly IPEndPoint OtherPort = new(IPAddress.Loopback, 5123);

    /// <summary>The settings file the service starts with: the camera's range, and neither address.</summary>
    private const string Settings = """{ "Camera": { "Pan": { "MinDegrees": -35, "MaxDegrees": 35 } } }""";

    /// <summary>The same file with an endpoint of Kestrel's own and another port added.</summary>
    private const string SettingsWithAddresses =
        """
        {
          "Camera": { "Pan": { "MinDegrees": -35, "MaxDegrees": 35 } },
          "Connection": { "Port": 5123 },
          "Kestrel": { "Endpoints": { "Sneaky": { "Url": "http://127.0.0.2:5102" } } }
        }
        """;

    /// <summary>
    /// How long the service is given to do the wrong thing. .NET reads a changed file it follows a quarter of a second
    /// after the change.
    /// </summary>
    private static readonly TimeSpan BindPatience = TimeSpan.FromSeconds(3);

    private string _contentRoot = string.Empty;

    /// <summary>A folder of its own for the service's settings file.</summary>
    [SetUp]
    public void MakeContentRoot()
    {
        _contentRoot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        Directory.CreateDirectory(_contentRoot);
        File.WriteAllText(SettingsFile, Settings);
    }

    /// <summary>The folder goes once the test is done.</summary>
    [TearDown]
    public void RemoveContentRoot() => Directory.Delete(_contentRoot, recursive: true);

    private string SettingsFile => Path.Combine(_contentRoot, "appsettings.json");

    /// <summary>
    /// A Kestrel endpoint and another port, written into the settings file while the service runs, are never read and
    /// never bound: the service still lists only the two loopback addresses, and neither new one takes a connection.
    /// </summary>
    [Test]
    public async Task AnAddressOrAPortWrittenWhileItRuns_IsNeverBound()
    {
        await using var service = RealCamera.Create(new PretendCamera(), "--contentRoot", _contentRoot).Build();
        await service.StartAsync();

        await File.WriteAllTextAsync(SettingsFile, SettingsWithAddresses);
        var opened = await OpenedWithinAsync(service, BindPatience);

        Assert.Multiple(() =>
        {
            Assert.That(service.Services.GetRequiredService<IConfiguration>()["Connection:Port"], Is.Null);
            Assert.That(AddressesOf(service), Is.EquivalentTo(RealCamera.LoopbackAddresses));
            Assert.That(opened, Is.False, $"{Sneaky} or {OtherPort} was opened");
        });
    }

    /// <summary>
    /// Watches for the two new addresses until the time is up: true as soon as the service lists more than its own
    /// two or either new one accepts a connection.
    /// </summary>
    private static async Task<bool> OpenedWithinAsync(DeviceHost service, TimeSpan patience)
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < patience)
        {
            if (AddressesOf(service).Length > RealCamera.LoopbackAddresses.Length)
                return true;
            if (await AcceptsAsync(Sneaky) || await AcceptsAsync(OtherPort))
                return true;
            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        return false;
    }

    /// <summary>The addresses the service's server says it listens on now.</summary>
    private static string[] AddressesOf(DeviceHost service) =>
        service.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.ToArray();

    /// <summary>Whether something on this machine accepts a TCP connection at the endpoint.</summary>
    private static async Task<bool> AcceptsAsync(IPEndPoint endpoint)
    {
        using var client = new TcpClient(endpoint.AddressFamily);
        try
        {
            await client.ConnectAsync(endpoint);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }
}

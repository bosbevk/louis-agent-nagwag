using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Guards;

/// <summary>
/// The device service on Kestrel, on real loopback sockets, while its settings file changes under it: an endpoint
/// written into the file while it runs is never bound, so it still listens on 127.0.0.1 and [::1] alone.
/// </summary>
[NonParallelizable]
public class ReloadTests
{
    /// <summary>The endpoint written in while the service runs: on this machine, but not one of the two.</summary>
    private static readonly IPEndPoint Sneaky = new(IPAddress.Parse("127.0.0.2"), 5102);

    /// <summary>The settings file the service starts with: the camera's range, and no Kestrel section.</summary>
    private const string Settings = """{ "Camera": { "MinDegrees": -35, "MaxDegrees": 35 } }""";

    /// <summary>The same file with an endpoint of Kestrel's own added.</summary>
    private const string SettingsWithAnEndpoint =
        """
        {
          "Camera": { "MinDegrees": -35, "MaxDegrees": 35 },
          "Kestrel": { "Endpoints": { "Sneaky": { "Url": "http://127.0.0.2:5102" } } }
        }
        """;

    /// <summary>How long the test waits for the settings to be read again after the file changes.</summary>
    private static readonly TimeSpan ReloadPatience = TimeSpan.FromSeconds(10);

    /// <summary>How long Kestrel is given to bind an endpoint once the settings were read again.</summary>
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
    /// A Kestrel endpoint written into the settings file while the service runs is read but never bound: the
    /// service still lists only the two loopback addresses, and the endpoint's address refuses a connection.
    /// </summary>
    [Test]
    public async Task AnEndpointWrittenWhileItRuns_IsNeverBound()
    {
        await using var service = DeviceServiceBuilder.Create(["--contentRoot", _contentRoot])
            .WithCamera(new PretendCamera())
            .Build();
        await service.StartAsync();
        var reloaded = ReloadOf(service.Services.GetRequiredService<IConfiguration>());

        await File.WriteAllTextAsync(SettingsFile, SettingsWithAnEndpoint);
        await reloaded.WaitAsync(ReloadPatience);
        var opened = await OpenedWithinAsync(service, BindPatience);

        Assert.Multiple(() =>
        {
            Assert.That(AddressesOf(service), Is.EquivalentTo(InMemoryDeviceService.LoopbackAddresses));
            Assert.That(opened, Is.False, $"{Sneaky} accepted a connection");
        });
    }

    /// <summary>Finishes the first time the settings are read again.</summary>
    private static Task ReloadOf(IConfiguration configuration)
    {
        var reloaded = new TaskCompletionSource();
        configuration.GetReloadToken().RegisterChangeCallback(_ => reloaded.TrySetResult(), null);
        return reloaded.Task;
    }

    /// <summary>
    /// Watches for the sneaky endpoint until the time is up: true as soon as the service lists more than the two or
    /// the endpoint accepts a connection.
    /// </summary>
    private static async Task<bool> OpenedWithinAsync(DeviceService service, TimeSpan patience)
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < patience)
        {
            if (AddressesOf(service).Length > InMemoryDeviceService.LoopbackAddresses.Length)
                return true;
            if (await AcceptsAsync(Sneaky))
                return true;
            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        return false;
    }

    /// <summary>The addresses the service's server says it listens on now.</summary>
    private static string[] AddressesOf(DeviceService service) =>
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

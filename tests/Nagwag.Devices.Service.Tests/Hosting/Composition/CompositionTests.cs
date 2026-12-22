using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Health.Reporting;

namespace Nagwag.Devices.Service.Tests.Hosting.Composition;

/// <summary>
/// Which parts a device runs as pretend, read the way an agent reads them, at nagwag://health over MCP, and told once
/// as the service starts: the camera's composition names its eight pretend parts, and a builder given no composition
/// names none.
/// </summary>
[NonParallelizable]
public class CompositionTests
{
    /// <summary>How long a start, a connection or a read may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The camera's composition's pretend parts, by their wire names in the enum's order.</summary>
    private static readonly string[] EightPretendParts =
    [
        "camera_module", "head_position", "radar", "heat_sensor", "thermal_sensor", "infrared_lights", "speaker",
        "board_link"
    ];

    /// <summary>
    /// The camera composed as its program composes it names every part it runs as pretend, in the enum's order, and
    /// never the frame store, which is the service's own.
    /// </summary>
    [Test]
    public async Task TheCamerasComposition_NamesItsEightPretendParts_NeverTheFrameStore()
    {
        await using var service = CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow())
            .WithWebHost(web => web.UseTestServer())
            .Build();
        var server = InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        await service.StartAsync().WaitAsync(Patience);
        await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);

        var pretend = await PretendPartsAsync(client);

        Assert.Multiple(() =>
        {
            Assert.That(pretend, Is.EqualTo(EightPretendParts));
            Assert.That(pretend ?? [], Does.Not.Contain("frame_store"));
        });
    }

    /// <summary>A device put together by hand, with no composition given, names no pretend part.</summary>
    [Test]
    public async Task ABuilderGivenNoComposition_NamesNoPretendPart()
    {
        await using var device = await InMemoryDeviceHost.StartAsync(new PretendCamera()).WaitAsync(Patience);

        var pretend = await PretendPartsAsync(device.Client);

        Assert.That(pretend, Is.EqualTo(Array.Empty<string>()));
    }

    /// <summary>
    /// As it starts, the camera composed as its program composes it tells whoever runs it, once, which parts are
    /// pretend, by their wire names.
    /// </summary>
    [Test]
    public async Task TheCamerasComposition_SaysAsItStarts_WhichPartsArePretend()
    {
        var builder = CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow());

        var lines = await StartLinesAsync(builder);

        var named = string.Join(", ", EightPretendParts);
        Assert.That(lines,
            Is.EqualTo((string[])[$"Information: The device service is starting with these parts pretend: {named}."]));
    }

    /// <summary>A composition that runs no part as pretend says so as it starts.</summary>
    [Test]
    public async Task AnEmptyComposition_SaysAsItStarts_ThatNoPartIsPretend()
    {
        var builder = CompleteCamera.Create(new PretendCamera()).WithComposition(new FittedComposition([]));

        var lines = await StartLinesAsync(builder);

        Assert.That(lines,
            Is.EqualTo((string[])["Information: The device service is starting with no part pretend."]));
    }

    /// <summary>A device put together by hand, with no composition given, says nothing of pretend parts.</summary>
    [Test]
    public async Task ABuilderGivenNoComposition_SaysNothingOfPretendParts()
    {
        var lines = await StartLinesAsync(CompleteCamera.Create(new PretendCamera()));

        Assert.That(lines, Is.Empty);
    }

    /// <summary>
    /// Builds and starts the service, every line it logs kept, and answers what the host itself logged, each with its
    /// level.
    /// </summary>
    private static async Task<string[]> StartLinesAsync(DeviceHostBuilder builder)
    {
        using var logs = new RecordingLogs();
        await using var service = builder
            .WithWebHost(web => web.UseTestServer()
                .ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)))
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);

        await service.StartAsync().WaitAsync(Patience);

        return
        [
            .. logs.Entries.Where(entry => entry.Category == typeof(DeviceHost).FullName)
                .Select(entry => $"{entry.Level}: {entry.Text}")
        ];
    }

    /// <summary>Reads the device's health over MCP, and the pretend parts it names.</summary>
    private static async Task<string?[]?> PretendPartsAsync(McpClient client)
    {
        var read = await client.ReadResourceAsync(HealthResource.Address).AsTask().WaitAsync(Patience);
        var health = (TextResourceContents)read.Contents.Single();
        return HealthResourceTests.PretendPartsIn(JsonElement.Parse(health.Text));
    }
}

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Frames.Strip.Drawing;
using Nagwag.Devices.Service.Frames.Strip.Words;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Frames.Strip.Joining;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

namespace Nagwag.Devices.Service.Tests.Tools.Strip;

/// <summary>
/// The strip on the Eye as its program puts it together: a pretend camera's photos have it, a real one's don't yet,
/// and a time zone nobody knows costs the strip alone.
/// </summary>
[NonParallelizable]
public sealed class FittedStripTests
{
    private const string Ordinary = "camera_capture_frame";
    private const string PicturesInWatching = "--Bench:PicturesInWatching=True";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>
    /// The very strip the painter draws lies under the photo: "Pretend", and the photo's own time as Johannesburg tells
    /// it.
    /// </summary>
    [TestCase(Ordinary)]
    [TestCase("camera_capture_adjusted")]
    public async Task APretendEyesPhoto_HasItsStrip(string tool)
    {
        await using var service = Built(new RecordingLogs(), out var server);
        await using var client = await StartAsync(service, server);

        var (link, read) = await CaptureAsync(client, tool);

        var reply = FrameReply.FindIn(link.Meta)!;
        var there = TimeZoneInfo.FindSystemTimeZoneById("Africa/Johannesburg");
        var words = new StripLabel(there, isPretend: true).WordsFor(reply.TakenAtUtc);
        var painted = new JoinedStripPainter().Paint(File.ReadAllBytes(Night001), words, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(reply.Strip.Outcome, Is.EqualTo(StripOutcome.PutOn));
            Assert.That(BlockReading.HeightIn(read), Is.EqualTo(reply.Strip.PhotoRows + reply.Strip.StripRows));
            Assert.That(link.Size, Is.EqualTo(read.Length));
            Assert.That(read, Is.EqualTo(painted.Jpeg.ToArray()));
        });
    }

    /// <summary>A real camera's driver gives its photo as it took it, and says the strip is switched off.</summary>
    [Test]
    public async Task ARealCamerasPhoto_IsAsItWasTaken()
    {
        var hardware = new PretendCameraHardware();
        await using var service = Built(new RecordingLogs(), out var server, hardware,
            "--Composition:Camera=Real", FixedEye.NoHead);
        await using var client = await StartAsync(service, server);

        var (link, read) = await CaptureAsync(client, Ordinary);

        Assert.That(FrameReply.FindIn(link.Meta)?.Strip,
            Is.EqualTo(StripReply.WithoutStrip(StripOutcome.SwitchedOff)));
        Assert.That(read, Is.EqualTo(File.ReadAllBytes(Night001)));
    }

    /// <summary>
    /// A zone this computer doesn't know, a key pasted there by mistake too, never stops the start. The log says so
    /// once, by the setting's name and never by what stands there, and each photo comes without its strip.
    /// </summary>
    [TestCase("Africa/Nowhere")]
    [TestCase("MADE-UP-KEY")]
    public async Task AZoneNobodyKnows_CostsTheStripAlone(string zone)
    {
        using var logs = new RecordingLogs();
        await using var service = Built(logs, out var server, hardware: null, $"--Device:TimeZone={zone}");
        await using var client = await StartAsync(service, server);

        var toldAtTheStart = SaidOfTheStrip(logs);
        var (first, read) = await CaptureAsync(client, Ordinary);
        var (second, _) = await CaptureAsync(client, Ordinary);

        var without = StripReply.WithoutStrip(StripOutcome.NotPutOn);
        Assert.Multiple(() =>
        {
            Assert.That(toldAtTheStart, Is.EqualTo(new[]
            {
                """
                Photos come without their strip: this computer doesn't know the time zone in the settings,
                Device:TimeZone. Give its name in the IANA list, such as Africa/Johannesburg, and start again.
                """
            }));
            Assert.That(SaidOfTheStrip(logs), Has.Length.EqualTo(1));
            Assert.That(logs.Entries.Select(entry => entry.Text), Has.None.Contain(zone));
            Assert.That(FrameReply.FindIn(first.Meta)?.Strip, Is.EqualTo(without));
            Assert.That(FrameReply.FindIn(second.Meta)?.Strip, Is.EqualTo(without));
            Assert.That(read, Is.EqualTo(File.ReadAllBytes(Night001)));
        });
    }

    /// <summary>The picture both pretend cameras show until told otherwise.</summary>
    private static string Night001 => Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures", "night-001.jpg");

    /// <summary>The Eye as its program composes it, with these settings, letting a picture in in Watching.</summary>
    private static DeviceHost Built(RecordingLogs logs, out TestServer server,
        PretendCameraHardware? hardware = null, params string[] args)
    {
        var builder = CameraComposition
            .Compose(CompleteCamera.Arguments([PicturesInWatching, .. args]), new PretendEventFlow())
            .WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)));
        if (hardware is not null)
            builder.WithCameraHardware(() => hardware);
        return CompositionTests.Built(builder, out server);
    }

    /// <summary>Starts it, waits until it watches, and connects.</summary>
    private static async Task<McpClient> StartAsync(DeviceHost service, TestServer server)
    {
        await service.StartAsync().WaitAsync(Patience);
        var states = service.Services.GetRequiredService<CameraStates>();
        await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");
        return await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
    }

    /// <summary>Takes a photo over MCP: its link, and the bytes behind it.</summary>
    private static async Task<(ResourceLinkBlock Link, byte[] Read)> CaptureAsync(McpClient client, string tool)
    {
        var answer = await client.CallToolAsync(tool).AsTask().WaitAsync(Patience);
        Assert.That(answer.IsError, Is.Not.True, "the photo was refused");
        var link = answer.Content.OfType<ResourceLinkBlock>().Single();
        var read = await client.ReadResourceAsync(link.Uri).AsTask().WaitAsync(Patience);
        return (link, ((BlobResourceContents)read.Contents.Single()).DecodedData.ToArray());
    }

    /// <summary>Every line about the strip.</summary>
    private static string[] SaidOfTheStrip(RecordingLogs logs) =>
        [.. logs.Entries.Select(entry => entry.Text).Where(text => text.Contains("strip"))];
}

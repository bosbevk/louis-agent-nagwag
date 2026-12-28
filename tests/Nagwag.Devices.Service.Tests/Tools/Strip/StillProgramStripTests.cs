using System.Collections.Concurrent;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Strip;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Board.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Frames.Strip.Drawing;
using Nagwag.Devices.Service.Frames.Strip.Words;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Presence;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.Qualification;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;
using Nagwag.Testing.Clocks;

namespace Nagwag.Devices.Service.Tests.Tools.Strip;

/// <summary>
/// The strip under a real Eye's photos: the whole service with the real camera's driver, on a still program the test
/// plays and a clock it moves.
/// </summary>
[NonParallelizable]
public sealed class StillProgramStripTests
{
    private const string Ordinary = "camera_capture_frame";
    private const string CloseUp = "camera_capture_adjusted";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    /// <summary>A photo as a camera writes it.</summary>
    private static readonly byte[] Photo =
        File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Camera", "Pictures", "night-001.jpg"));

    private readonly ConcurrentQueue<TimedStill> _started = [];
    private DeadlineClock _clock = null!;
    private DeviceHost _service = null!;
    private McpClient _client = null!;

    /// <summary>Starts the Eye, whose camera proves itself with a first photo, and waits until it watches.</summary>
    [SetUp]
    public async Task SetUp()
    {
        _started.Clear();
        _clock = new DeadlineClock(new DateTimeOffset(2026, 12, 28, 21, 0, 0, TimeSpan.Zero));
        _service = CompositionTests.Built(Composed(), out var server);
        var starting = _service.StartAsync();
        await (await NextStillAsync()).FinishAsync(Photo);
        await starting.WaitAsync(Patience);
        var states = _service.Services.GetRequiredService<CameraStates>();
        await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");
        _client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
    }

    /// <summary>Closes the client, then stops the Eye.</summary>
    [TearDown]
    public async Task TearDown()
    {
        if (_client is not null) await _client.DisposeAsync();
        await _service.DisposeAsync();
    }

    /// <summary>
    /// An ordinary photo and a close-up come with the very strip the painter draws, which joins it with the photo's
    /// own data unchanged. It never says "Pretend".
    /// </summary>
    [TestCase(Ordinary)]
    [TestCase(CloseUp)]
    public async Task ARealPhoto_HasItsStrip_AndNeverSaysPretend(string tool)
    {
        var asked = AskAsync(tool);
        await (await NextStillAsync()).FinishAsync(Photo);

        var (reply, read) = await ReadAsync(await asked);

        var there = TimeZoneInfo.FindSystemTimeZoneById("Africa/Johannesburg");
        var words = new StripLabel(there, isPretend: false).WordsFor(reply.TakenAtUtc);
        var painted = new JoinedStripPainter().Paint(Photo, words, CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(reply.Strip, Is.EqualTo(new StripReply(StripOutcome.PutOn, 34, 960)));
            Assert.That(read, Is.EqualTo(painted.Jpeg.ToArray()));
        });
    }

    /// <summary>A photo no strip can be joined under still comes, byte for byte as the camera gave it.</summary>
    [TestCase(Ordinary)]
    [TestCase(CloseUp)]
    public async Task APhotoNoStripFitsUnder_ComesAsItWas(string tool)
    {
        byte[] unknown = [0xFF, 0xD8, .. new byte[RpicamLimits.Provisional.SmallestJpegBytes], 0xFF, 0xD9];
        var asked = AskAsync(tool);
        await (await NextStillAsync()).FinishAsync(unknown);

        var (reply, read) = await ReadAsync(await asked);

        Assert.That(reply.Strip, Is.EqualTo(StripReply.WithoutStrip(StripOutcome.NotPutOn)));
        Assert.That(read, Is.EqualTo(unknown));
    }

    /// <summary>
    /// A photo that waited for a close-up to give way and then took almost all of its own time comes the moment the
    /// camera has it, without a strip.
    /// </summary>
    [Test]
    public async Task ASlowPhoto_ComesInTimeWithoutAStrip()
    {
        var closeUp = AskAsync(CloseUp);
        var first = await NextStillAsync();
        var asked = AskAsync(Ordinary);
        await ControllerRig.UntilAsync(() => _clock.CountSet(TimeSpan.FromSeconds(3)) > 0, "The wait for the close-up");
        _clock.Advance(TimeSpan.FromSeconds(2.9));
        await first.FinishAsync(Photo);
        var second = await NextStillAsync();
        _clock.Advance(TimeSpan.FromSeconds(6.8));
        await second.FinishAsync(Photo);

        var (reply, read) = await ReadAsync(await asked);

        Assert.That((await closeUp).IsError, Is.True, "the close-up gave way");
        Assert.That(reply.Strip, Is.EqualTo(StripReply.WithoutStrip(StripOutcome.NotPutOn)));
        Assert.That(read, Is.EqualTo(Photo));
    }

    /// <summary>The real camera's service as its settings compose it, with nobody to be seen.</summary>
    private DeviceHostBuilder Composed()
    {
        var args = CompleteCamera.Arguments(
            ["--Composition:Camera=Real", FixedEye.NoHead, "--Bench:PicturesInWatching=True"]);
        var hardware = new RpicamCameraHardware(new StillSettings(), RpicamLimits.Provisional, _clock,
            _ => StartAStill(), () => null);
        return CameraComposition.Compose(args, new PretendEventFlow())
            .WithCameraHardware(() => hardware)
            .WithPresenceSensor(new FailingPresence())
            .WithWebHost(web => web.ConfigureServices(services => services
                .AddSingleton<TimeProvider>(_clock)
                .AddSingleton<IPiThermometer>(new PretendPiThermometer())));
    }

    /// <summary>A still's program, kept for the test to play.</summary>
    private TimedStill StartAStill()
    {
        var still = new TimedStill();
        _started.Enqueue(still);
        return still;
    }

    /// <summary>Waits until the camera has begun its next still, and gives that.</summary>
    private async Task<TimedStill> NextStillAsync()
    {
        TimedStill? still = null;
        await ControllerRig.UntilAsync(() => _started.TryDequeue(out still), "The camera's next still");
        return still!;
    }

    /// <summary>Asks for a photo as an agent would.</summary>
    private Task<CallToolResult> AskAsync(string tool) => _client.CallToolAsync(tool).AsTask().WaitAsync(Patience);

    /// <summary>What a program reads beside the photo's link, and the bytes behind it.</summary>
    private async Task<(FrameReply Reply, byte[] Read)> ReadAsync(CallToolResult answer)
    {
        Assert.That(answer.IsError, Is.Not.True, "the photo was refused");
        var link = answer.Content.OfType<ResourceLinkBlock>().Single();
        var read = await _client.ReadResourceAsync(link.Uri).AsTask().WaitAsync(Patience);
        return (FrameReply.FindIn(link.Meta)!, ((BlobResourceContents)read.Contents.Single()).DecodedData.ToArray());
    }
}

using System.Text;
using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Composition;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

namespace Nagwag.Devices.Service.Tests.Settings.Stills;

/// <summary>
/// Whether the photos the Eye gives somebody look for focus: off as shipped, on only inside the usual time and never on
/// a camera that can be kept open, and a setting nobody can read stops the start.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0006-what-nagwag-may-do-alone.md">decision record 0006: what Nagwag may do alone</seealso>
[NonParallelizable]
public sealed class UsualPictureFocusTests
{
    /// <summary>The setting's key.</summary>
    private const string Key = "CameraStill:UsualPicturesSearchForFocus";

    /// <summary>The setting turned on, on the start line.</summary>
    private const string TurnedOn = $"--{Key}=True";

    /// <summary>What the start warns when the setting is on, written out so its words can't change unseen.</summary>
    private const string Warned =
        "CameraStill:UsualPicturesSearchForFocus is on: a photo that is asked for looks for focus inside its usual " +
        "time, so it may be sharp on the wrong thing, or soft in the dark, and the Eye may notice less.";

    /// <summary>What it warns when the camera can be kept open, where the setting does nothing.</summary>
    private const string DoesNothing =
        "CameraStill:UsualPicturesSearchForFocus is on, but this camera can be kept open, so it does nothing: every " +
        "photo is taken with the lens held.";

    /// <summary>How long a start, a call or a stop may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A usual photo that looks for focus, as the port is asked for it.</summary>
    private static readonly PictureRequest Searching = new()
    {
        Focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) { KeepsTheUsualTime = true }
    };

    private PretendCameraHardware _hardware = null!;

    /// <summary>Fresh pretend camera hardware for each test.</summary>
    [SetUp]
    public void SetUp() => _hardware = new PretendCameraHardware();

    /// <summary>As the service ships, a caller's photo is taken with the lens held, and nothing is said.</summary>
    [Test]
    public async Task AsShipped_ACallersPhoto_IsAskedForWithTheLensHeld()
    {
        var taken = await TakeOnePictureAsync(RealCamera());

        Assert.Multiple(() =>
        {
            Assert.That(_hardware.Requests, Is.EqualTo(new[] { PictureRequest.Usual, PictureRequest.Usual }));
            Assert.That(taken.Said, Is.Empty);
        });
    }

    /// <summary>
    /// Turned on, a caller's photo looks for focus inside the usual time, the start's own photo stays held, and the
    /// start warns once.
    /// </summary>
    [Test]
    public async Task TurnedOn_ACallersPhotoSearches_TheStartsStaysHeld_AndItIsSaidOnce()
    {
        var taken = await TakeOnePictureAsync(RealCamera(TurnedOn));

        Assert.Multiple(() =>
        {
            Assert.That(_hardware.Requests, Is.EqualTo(new[] { PictureRequest.Usual, Searching }));
            Assert.That(taken.Said, Is.EqualTo(new[] { (LogLevel.Warning, Warned) }));
        });
    }

    /// <summary>A search that finds nothing still gives its photo, takes no second one and faults nothing.</summary>
    [Test]
    public async Task APhotoThatFindsNoFocus_IsStillGiven_WithNoSecondOne_AndNoPartDown()
    {
        _hardware.Lens.EndSearches(FocusResult.NotFound, 1);

        var taken = await TakeOnePictureAsync(RealCamera(TurnedOn));

        Assert.Multiple(() =>
        {
            Assert.That(taken.Picture.IsError, Is.Not.True);
            Assert.That(taken.Picture.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1));
            Assert.That(_hardware.StillsStarted, Is.EqualTo(2), "the start's and the caller's");
            Assert.That(taken.Module, Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        });
    }

    /// <summary>
    /// Beside a camera that can be kept open the setting does nothing: its photos are held, and the start says so.
    /// </summary>
    [Test]
    public async Task BesideACameraThatCanStayOpen_EveryPhotoIsHeld_AndTheStartSaysTheSettingDoesNothing()
    {
        var taken = await TakeOnePictureAsync(OpenCamera());

        Assert.Multiple(() =>
        {
            Assert.That(taken.Picture.IsError, Is.Not.True,
                string.Concat(taken.Picture.Content.OfType<TextContentBlock>().Select(block => block.Text)));
            Assert.That(_hardware.Requests, Is.All.EqualTo(PictureRequest.Usual));
            Assert.That(taken.Said, Is.EqualTo(new[] { (LogLevel.Warning, DoesNothing) }));
        });
    }

    /// <summary>A setting that holds nothing, or a word that is neither true nor false, stops the start.</summary>
    [TestCase("null")]
    [TestCase("\"\"")]
    [TestCase("\"yes\"")]
    [TestCase("\"1\"")]
    public async Task ASettingNobodyCanRead_StopsTheStart_NamingItsKey(string json)
    {
        var refusal = await RefusalOfAStartAsync(json);

        Assert.That(refusal?.Message, Does.Contain(Key));
    }

    /// <summary>Beside the refusals: true and false are read, in any letter case.</summary>
    [TestCase("\"true\"")]
    [TestCase("\"True\"")]
    [TestCase("\"False\"")]
    public async Task TrueOrFalse_Starts(string json) =>
        Assert.That(await RefusalOfAStartAsync(json), Is.Null);

    /// <summary>
    /// The camera composed with its real driver over the pretend hardware, beside a cool pretend Pi, with the bench's
    /// switch on so a caller may take a photo while it watches.
    /// </summary>
    private DeviceHostBuilder RealCamera(params string[] args)
    {
        string[] arguments = CompleteCamera.Arguments(
            ["--Composition:Camera=Real", FixedEye.NoHead, "--Bench:PicturesInWatching=True", .. args]);
        var builder = CameraComposition.Compose(arguments, new PretendEventFlow())
            .WithCameraHardware(() => _hardware);
        return CompleteCamera.BesideAPretendPi(builder);
    }

    /// <summary>The same Eye on a camera that can be kept open, with the setting on.</summary>
    private DeviceHostBuilder OpenCamera()
    {
        var feeds = new PretendCameraFeedPort(TimeProvider.System);
        var heat = new CameraHeat(HeatLimits.Highest, TimeProvider.System);
        heat.JudgePi(new PiTemperature(Celsius: 40, TimeProvider.System.GetTimestamp()));
        var open = new FedCameraHardware(feeds, _hardware, heat, FeedLimits.Provisional, TimeProvider.System);
        var driver = new CameraDriver(open, QuietWatch.BuildOver(open.OwnHeat),
            new CameraLog(NullLogger<CameraLog>.Instance), TimeProvider.System);
        return CompleteCamera.Create(driver, "--Bench:PicturesInWatching=True", TurnedOn);
    }

    /// <summary>
    /// Starts the service, takes one caller's photo while it watches, and stops it; the answer, the camera module's
    /// health after it, and every line the host logged about the setting.
    /// </summary>
    private static async Task<(CallToolResult Picture, PartHealth Module, (LogLevel, string)[] Said)>
        TakeOnePictureAsync(DeviceHostBuilder builder)
    {
        using var logs = new RecordingLogs();
        builder.WithWebHost(web => web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)));
        await using var service = CompositionTests.Built(builder, out var server);
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        CallToolResult? picture = null;
        PartHealth? module = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The device's watch");
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            picture = await client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask().WaitAsync(Patience);
            module = register.Parts.Single(health => health.Part == DevicePart.CameraModule);
        });

        Assert.That(thrown, Is.Null);
        var said = logs.Entries.Where(entry => entry.Category == typeof(DeviceHost).FullName
            && entry.Text.Contains(Key, StringComparison.Ordinal));
        return (picture!, module!, [.. said.Select(entry => (entry.Level, entry.Text.ReplaceLineEndings(" ")))]);
    }

    /// <summary>
    /// What stopped a service whose settings give the key this value, written as JSON, or nothing when it started and
    /// stopped clean.
    /// </summary>
    private static async Task<Exception?> RefusalOfAStartAsync(string json)
    {
        var section = Key.Split(':');
        var settings = new MemoryStream(Encoding.UTF8.GetBytes(
            $$"""{ "{{section[0]}}": { "{{section[1]}}": {{json}} } }"""));
        try
        {
            var builder = CompleteCamera.Create(new PretendCamera());
            ((IConfigurationBuilder)builder.Configuration).AddJsonStream(settings);
            await using var service = builder.WithWebHost(web => web.UseTestServer()).Build();
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            var started = service.Services.GetRequiredService<StartupSignal>()
                .WaitUntilOpenAsync(CancellationToken.None);

            // A refused start ends the run by itself; one that opens is asked to stop, so nothing outlives the test.
            var running = service.RunAsync();
            await Task.WhenAny(started, running).WaitAsync(Patience);
            service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
            await running.WaitAsync(Patience);
            return null;
        }
        catch (Exception refused)
        {
            return refused;
        }
    }
}

using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Presence.Unnoticed;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

namespace Nagwag.Devices.Service.Tests.Hosting.Composition;

/// <summary>
/// The camera's driver as its setting picks it: the pretend one unless it names the real one, which runs over the
/// board's camera, or here over the pretend hardware, and never falls back to the twin. It has no motors, and the
/// device it makes is ready and watches without them.
/// </summary>
[NonParallelizable]
public sealed class RealCameraCompositionTests
{
    /// <summary>How long a start, a connection or a call may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The settings that compose the camera with its real driver, which has no head.</summary>
    private static readonly string[] RealCameraArguments = ["--Composition:Camera=Real", FixedEye.NoHead];

    /// <summary>The environment variable a shell sets the camera's driver with.</summary>
    private const string CameraVariable = "Composition__Camera";

    /// <summary>The pretend parts under a real camera: all but its module, in the enum's order.</summary>
    private static readonly string[] AllButTheCamera =
        ["radar", "heat_sensor", "thermal_sensor", "infrared_lights", "speaker", "board_link"];

    /// <summary>The pretend parts with the camera and presence both real, in the enum's order.</summary>
    private static readonly string[] AllButTheCameraAndPresence =
        ["thermal_sensor", "infrared_lights", "speaker", "board_link"];

    /// <summary>What the device says of the head it was put together without.</summary>
    private static readonly PartHealth HeadNotFitted =
        new(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted);

    private PretendCameraHardware _hardware = null!;

    /// <summary>Fresh pretend camera hardware for each test.</summary>
    [SetUp]
    public void SetUp() => _hardware = new PretendCameraHardware();

    /// <summary>With no camera setting at all, the composition chooses the pretend driver.</summary>
    [Test]
    public void NoSetting_ChoosesThePretendCamera()
    {
        var none = new ConfigurationBuilder().Build();

        var composition = CompositionOptions.From(none);

        Assert.That(composition.Camera, Is.EqualTo(DriverSource.Pretend));
    }

    /// <summary>
    /// A real camera over the board's own hardware is made and let go without a start, on a machine with no camera,
    /// since nothing it is made with starts a program until the start qualifies the driver.
    /// </summary>
    [Test]
    public async Task RealCamera_OverTheBoardsOwnHardware_IsMadeAndLetGo_WithoutAStart()
    {
        await using var service = CompositionTests.Built(
            CameraComposition.Compose(CompleteCamera.Arguments(RealCameraArguments), new PretendEventFlow()), out _);

        Assert.Multiple(() =>
        {
            Assert.That(service.Services.GetRequiredService<ICamera>(), Is.InstanceOf<CameraDriver>());
            Assert.That(service.Services.GetService<ICameraHardware>(), Is.InstanceOf<RpicamCameraHardware>());
        });
    }

    /// <summary>
    /// The board's own hardware is made with the two times of a still that looks for focus as the service's settings
    /// give them, and nothing is started.
    /// </summary>
    [Test]
    public async Task TheBoardsOwnHardware_HasTheTwoFocusTimes_TheSettingsGive()
    {
        string[] arguments = CompleteCamera.Arguments(
            [.. RealCameraArguments, "--CameraStill:FocusSettle=00:00:02", "--CameraStill:FocusTimeout=00:00:06"]);
        await using var service = CompositionTests.Built(
            CameraComposition.Compose(arguments, new PretendEventFlow()), out _);

        var hardware = service.Services.GetService<ICameraHardware>() as RpicamCameraHardware;

        Assert.That((hardware?.Settings.FocusSettle, hardware?.Settings.FocusTimeout),
            Is.EqualTo((TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(6))));
    }

    /// <summary>
    /// Under a real camera, the device's health names every other part pretend, and never its own.
    /// </summary>
    [Test]
    public async Task RealCamera_LeavesTheOtherSixPartsPretend()
    {
        await using var service = CompositionTests.Built(RealCamera(), out var server);

        var pretend = await PretendPartsOfARunAsync(service, server);

        Assert.That(pretend, Is.EqualTo(AllButTheCamera));
    }

    /// <summary>With the camera and presence both real, health names only the four parts left.</summary>
    [Test]
    public async Task RealCameraAndPresence_LeaveFourPartsPretend()
    {
        var builder = RealCamera("--Composition:Presence=Real")
            .WithPresenceLines(() => new PretendSensorLines())
            .WithRadarPort(_ => new PretendRadarPort());
        await using var service = CompositionTests.Built(builder, out var server);

        var pretend = await PretendPartsOfARunAsync(service, server);

        Assert.That(pretend, Is.EqualTo(AllButTheCameraAndPresence));
    }

    /// <summary>
    /// A real camera left in the process's environment, as a shell on the bench may leave it, never reaches a test's
    /// camera, which is still the pretend one.
    /// </summary>
    [Test]
    public async Task RealCameraInTheEnvironment_LeavesATestsCameraPretend()
    {
        var left = Environment.GetEnvironmentVariable(CameraVariable);
        Environment.SetEnvironmentVariable(CameraVariable, "Real");
        try
        {
            await using var service = CompositionTests.Built(
                CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow()), out _);

            Assert.That(service.Services.GetRequiredService<ICamera>(), Is.InstanceOf<PretendCamera>());
        }
        finally
        {
            Environment.SetEnvironmentVariable(CameraVariable, left);
        }
    }

    /// <summary>
    /// A real camera whose first still fails starts with its module down for that reason and the device in Fault, and
    /// the camera it runs on is still the real driver, never its twin.
    /// </summary>
    [Test]
    public async Task RealCamera_WhoseFirstStillFails_RunsInFault_NeverOnTheTwin()
    {
        _hardware.Fail(CameraCause.HeldElsewhere);
        await using var service = CompositionTests.Built(RealCamera(), out _);
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        IReadOnlyList<PartHealth> cameraParts = [];

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Fault, "The device's Fault");
            cameraParts = [.. register.Parts.Where(health => ICamera.Parts.Contains(health.Part))];
        });

        // The head isn't fitted, which is no fault, so the module alone brought the device to Fault.
        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(service.Services.GetRequiredService<ICamera>(), Is.InstanceOf<CameraDriver>());
            Assert.That(cameraParts, Is.EquivalentTo(new[]
            {
                new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.HardwareFault),
                HeadNotFitted
            }));
        });
    }

    /// <summary>
    /// The real camera with no head is ready and watches by itself, with the head not fitted rather than broken. No
    /// turning tool is offered, a picture is refused while it watches, and it stops clean from there.
    /// </summary>
    [Test]
    public async Task CameraReal_WithNoHead_IsReady_AndWatches()
    {
        await using var service = CompositionTests.Built(RealCamera(), out var server);
        var states = service.Services.GetRequiredService<CameraStates>();
        HealthReply? page = null;
        string[] tools = [];
        CallToolResult? picture = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The device's watch");
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            page = await UncountedDrive.ReadPageAsync(client).WaitAsync(Patience);
            var listed = await client.ListToolsAsync().AsTask().WaitAsync(Patience);
            tools = [.. listed.Select(tool => tool.Name)];
            picture = await client.CallToolAsync(DeviceTool.CameraCaptureFrame.Wire()).AsTask().WaitAsync(Patience);
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(service.Services.GetRequiredService<ICamera>(), Is.InstanceOf<CameraDriver>());
            Assert.That((page?.State, page?.Readiness), Is.EqualTo((OperatingState.Watching, Readiness.Ready)));
            Assert.That(page?.Parts, Does.Contain(PartHealth.Ok(DevicePart.CameraModule)));
            Assert.That(page?.Parts, Does.Contain(HeadNotFitted));
            Assert.That(tools, Does.Contain("camera_capture_frame"));
            Assert.That(tools, Has.None.EqualTo("camera_set_pan").And.None.EqualTo("camera_set_tilt"));
            Assert.That(picture?.Content.OfType<TextContentBlock>().Single().Text, Is.EqualTo(
                "camera_capture_frame isn't allowed while the camera is in Watching, so nothing was asked."));
            Assert.That(_hardware.StillsStarted, Is.EqualTo(1), "the start's own still alone");
        });
    }

    /// <summary>
    /// On the settings the program ships, whose ranges ask for more than a camera without motors can do, the real
    /// camera starts, and the log says once that it turns nowhere, however many pictures are taken after.
    /// </summary>
    [Test]
    public async Task CameraReal_OnTheShippedSettings_Starts_AndSaysOnceThatItHasNoMotors()
    {
        using var logs = new RecordingLogs();
        var builder = RealCamera().WithWebHost(web =>
            web.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)));
        await using var service = CompositionTests.Built(builder, out _);
        var camera = service.Services.GetRequiredService<ICamera>();

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(Patience);
            await camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None).WaitAsync(Patience);
        });

        // Any line on motors counts, so a second one in other words is found too.
        var said = logs.Entries.Where(entry => entry.Text.Contains("motor", StringComparison.OrdinalIgnoreCase))
            .Select(entry => (entry.Category, entry.Level, entry.Text));
        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(_hardware.StillsStarted, Is.EqualTo(3), "the start's own still and the two after");
            Assert.That(said, Is.EqualTo(new[]
            {
                (typeof(DeviceHost).FullName, LogLevel.Information,
                    "This Eye has no motors, so it offers no turning.")
            }));
        });
    }

    /// <summary>
    /// The camera composed with its real driver, over the test's pretend hardware in place of the board's, with these
    /// arguments, so no test starts it over a real camera.
    /// </summary>
    private DeviceHostBuilder RealCamera(params string[] args) =>
        CameraComposition.Compose(CompleteCamera.Arguments([.. RealCameraArguments, .. args]), new PretendEventFlow())
            .WithCameraHardware(() => _hardware);

    /// <summary>Runs the service, reads the pretend parts its health names, and stops it.</summary>
    private static async Task<string?[]?> PretendPartsOfARunAsync(DeviceHost service, TestServer server)
    {
        string?[]? pretend = null;
        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            pretend = await CompositionTests.PretendPartsAsync(client);
        });

        Assert.That(thrown, Is.Null);
        return pretend;
    }
}

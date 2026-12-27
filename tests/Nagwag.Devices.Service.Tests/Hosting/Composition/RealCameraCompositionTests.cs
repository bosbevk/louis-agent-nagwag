using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;

namespace Nagwag.Devices.Service.Tests.Hosting.Composition;

/// <summary>
/// The camera's driver as its setting picks it: the pretend one unless it names the real one, which runs over the
/// board's camera, or here over the pretend hardware, and never falls back to the twin. Its head has no motor, so the
/// device sits in Fault, where a picture may still be asked for and a turn may not.
/// </summary>
[NonParallelizable]
public sealed class RealCameraCompositionTests
{
    /// <summary>How long a start, a connection or a call may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The setting that composes the camera with its real driver.</summary>
    private const string RealCameraArgument = "--Composition:Camera=Real";

    /// <summary>The environment variable a shell sets the camera's driver with.</summary>
    private const string CameraVariable = "Composition__Camera";

    /// <summary>The pretend parts under a real camera: all but its module and its head, in the enum's order.</summary>
    private static readonly string[] AllButTheCamera =
        ["radar", "heat_sensor", "thermal_sensor", "infrared_lights", "speaker", "board_link"];

    /// <summary>The pretend parts with the camera and presence both real, in the enum's order.</summary>
    private static readonly string[] AllButTheCameraAndPresence =
        ["thermal_sensor", "infrared_lights", "speaker", "board_link"];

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
            CameraComposition.Compose(CompleteCamera.Arguments([RealCameraArgument]), new PretendEventFlow()), out _);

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
            [RealCameraArgument, "--CameraStill:FocusSettle=00:00:02", "--CameraStill:FocusTimeout=00:00:06"]);
        await using var service = CompositionTests.Built(
            CameraComposition.Compose(arguments, new PretendEventFlow()), out _);

        var hardware = service.Services.GetService<ICameraHardware>() as RpicamCameraHardware;

        Assert.That((hardware?.Settings.FocusSettle, hardware?.Settings.FocusTimeout),
            Is.EqualTo((TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(6))));
    }

    /// <summary>
    /// Under a real camera, the device's health names every other part pretend, and neither of its own.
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
        var inUse = new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.InUse);
        await using var service = CompositionTests.Built(RealCamera(), out _);
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        IReadOnlyList<PartHealth> cameraParts = [];

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            // The head alone already brings Fault, so the module's own reason is waited for first.
            await ControllerRig.UntilAsync(() => register.Parts.Contains(inUse), "The module in use");
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Fault, "The device's Fault");
            cameraParts = [.. register.Parts.Where(health => ICamera.Parts.Contains(health.Part))];
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(service.Services.GetRequiredService<ICamera>(), Is.InstanceOf<CameraDriver>());
            Assert.That(cameraParts, Is.EquivalentTo(new[] { inUse, Faulty(DevicePart.HeadPosition) }));
        });
    }

    /// <summary>
    /// A camera whose head has no motor says the head is down as a hardware fault, so the device sits in Fault: a
    /// picture is still let in there, while a turn is refused for the state and the head stays at home.
    /// </summary>
    [Test]
    public async Task CameraReal_HeadHasNoMotor_IsHardwareFault_AndTheDeviceSitsInFault_WhereACaptureIsLetIn()
    {
        await using var service = CompositionTests.Built(RealCamera(), out var server);
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        var notNow = new StateRefusedHoles(DeviceTool.CameraSetPan.Wire(), OperatingState.Fault);
        var pan = new Dictionary<string, object?> { ["degrees"] = 0 };
        PartHealth? head = null;
        CallToolResult? picture = null;
        CallToolResult? turn = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Fault, "The device's Fault");
            head = register.Parts.Single(health => health.Part == DevicePart.HeadPosition);
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            picture = await CallAsync(client, DeviceTool.CameraCaptureFrame);
            turn = await CallAsync(client, DeviceTool.CameraSetPan, pan);
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(head, Is.EqualTo(Faulty(DevicePart.HeadPosition)));
            Assert.That(picture?.Content.OfType<ResourceLinkBlock>().SingleOrDefault()?.Uri,
                Does.StartWith("nagwag://"));
            Assert.That(turn?.Content.OfType<TextContentBlock>().Single().Text,
                Is.EqualTo(MessageText.Format(GateToolMessage.StateRefused, notNow)));
            Assert.That(service.Services.GetRequiredService<ICamera>().Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>
    /// On the settings the program ships, whose ranges ask for more than a head with no motor can do, the real camera
    /// starts, and its log says once that the head has no motor, however many pictures are taken after.
    /// </summary>
    [Test]
    public async Task CameraReal_OnTheShippedSettings_Starts_AndSaysOnceThatItsHeadHasNoMotor()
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

        var said = logs.Entries.Where(entry => entry.Category == typeof(CameraLog).FullName)
            .Select(entry => entry.Text)
            .Where(line => line == MessageText.Template(CameraMessage.HeadHasNoMotor));
        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(_hardware.StillsStarted, Is.EqualTo(3), "the start's own still and the two after");
            Assert.That(said.Count(), Is.EqualTo(1));
        });
    }

    /// <summary>
    /// The camera composed with its real driver, over the test's pretend hardware in place of the board's, with these
    /// arguments, so no test starts it over a real camera.
    /// </summary>
    private DeviceHostBuilder RealCamera(params string[] args) =>
        CameraComposition.Compose(CompleteCamera.Arguments([RealCameraArgument, .. args]), new PretendEventFlow())
            .WithCameraHardware(() => _hardware);

    /// <summary>This part, down for a hardware fault.</summary>
    private static PartHealth Faulty(DevicePart part) =>
        new(part, PartCondition.Unavailable, PartReason.HardwareFault);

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

    /// <summary>Calls this tool as an agent would; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> CallAsync(
        McpClient client, DeviceTool tool, Dictionary<string, object?>? arguments = null) =>
        await client.CallToolAsync(tool.Wire(), arguments).AsTask().WaitAsync(Patience);
}

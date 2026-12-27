using System.Reflection;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Messages.ControllerSettings;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes.Sampling;
using Nagwag.Devices.Service.Messages.HealthSettings;
using Nagwag.Devices.Service.Messages.HealthSettings.Holes;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The builder serves the tools of the parts it is given, refuses a camera missing a part its profile needs, hands the
/// register what it was given, and before anything is built refuses a setting that would give the service an address.
/// The camera's ranges are an option, an axis refused when it runs backwards, leaves out its home or is wider than the
/// camera turns, and a key under Camera: that no setting has stops the start; a narrower range is the one the tool
/// keeps.
/// </summary>
public class DeviceHostBuilderTests
{
    /// <summary>The key that sets the pan's lowest angle, as a board's settings spell it.</summary>
    private const string PanMinKey = "Camera:Pan:MinDegrees";

    /// <summary>The key that sets the pan's highest angle.</summary>
    private const string PanMaxKey = "Camera:Pan:MaxDegrees";

    /// <summary>
    /// An address supplied on purpose, as an endpoint (the key Kestrel__Endpoints__External__Url sets) or as urls
    /// (the key ASPNETCORE_URLS and --urls set), is refused, naming the key.
    /// </summary>
    [TestCase("--Kestrel:Endpoints:External:Url=http://0.0.0.0:5100", "Kestrel:Endpoints:External:Url")]
    [TestCase("--urls=http://0.0.0.0:5100", "urls")]
    public void AnAddressInTheSettings_IsRefused_NamingTheKey(string argument, string key)
    {
        var builder = CompleteCamera.Create(new PretendCamera(), argument);
        var opening = new OpeningSettingHoles(key);

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message, Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.OpeningSetting, opening)));
    }

    /// <summary>A builder given nothing is refused for the first part a camera needs, its camera module.</summary>
    [Test]
    public void ABuilderGivenNothing_IsRefused_NamingTheCameraModule()
    {
        var builder = DeviceHostBuilder.Create(DeviceProfile.Camera, []);
        var module = new RequiredPartMissingHoles("camera_module");

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.RequiredPartMissing, module)));
    }

    /// <summary>A camera given every part but its speaker is refused, naming the speaker.</summary>
    [Test]
    public void ACameraWithNoSpeaker_IsRefused_NamingIt()
    {
        var builder = DeviceHostBuilder.Create(DeviceProfile.Camera, [])
            .WithCamera(new PretendCamera())
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithThermalSensor(new PretendThermalSensor());
        var speaker = new RequiredPartMissingHoles("speaker");

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.RequiredPartMissing, speaker)));
    }

    /// <summary>A camera given every part but no event flow is refused, saying the flow is missing.</summary>
    [Test]
    public void ACameraWithNoEventFlow_IsRefused()
    {
        var builder = DeviceHostBuilder.Create(DeviceProfile.Camera, [])
            .WithCamera(new PretendCamera())
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithSpeaker(new PretendSpeaker());

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message, Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.EventFlowMissing)));
    }

    /// <summary>A camera given nothing that senses presence is refused, naming the radar or the heat sensor.</summary>
    [Test]
    public void ACameraWithNoPresenceSensor_IsRefused_NamingTheRadarOrTheHeatSensor()
    {
        var builder = DeviceHostBuilder.Create(DeviceProfile.Camera, [])
            .WithCamera(new PretendCamera())
            .WithSpeaker(new PretendSpeaker());
        var presence = new RequiredCapabilityMissingHoles("radar or heat_sensor");

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.RequiredCapabilityMissing, presence)));
    }

    /// <summary>A camera with no thermal sensor starts, since the profile takes it as optional.</summary>
    [Test]
    public void ACameraWithNoThermalSensor_IsBuilt() =>
        Assert.DoesNotThrowAsync(async () =>
        {
            await using var service = CameraWithoutTheThermalSensor().Build();
        });

    /// <summary>
    /// The service's register starts with each part as the builder was given it: the camera's parts not checked
    /// yet, the thermal sensor left out not fitted, and a part with no driver not monitored.
    /// </summary>
    [Test]
    public async Task TheRegister_StartsWithEachPartAsTheBuilderWasGivenIt()
    {
        await using var service = CameraWithoutTheThermalSensor().Build();
        var register = service.Services.GetRequiredService<HealthRegister>();
        var conditions = register.Parts.ToDictionary(health => health.Part, health => health.Condition);

        Assert.Multiple(() =>
        {
            Assert.That(conditions[DevicePart.CameraModule], Is.EqualTo(PartCondition.Unavailable));
            Assert.That(conditions[DevicePart.FrameStore], Is.EqualTo(PartCondition.Unavailable));
            Assert.That(conditions[DevicePart.Radar], Is.EqualTo(PartCondition.Unavailable));
            Assert.That(conditions[DevicePart.Speaker], Is.EqualTo(PartCondition.Unavailable));
            Assert.That(conditions[DevicePart.ThermalSensor], Is.EqualTo(PartCondition.NotFitted));
            Assert.That(conditions[DevicePart.Microphones], Is.EqualTo(PartCondition.NotMonitored));
            Assert.That(service.Services.GetService<PartCalls>(), Is.Not.Null);
        });
    }

    /// <summary>
    /// A camera given no lights serves the six tools of its other parts, its pictures' address as a template and its
    /// health as the one resource listed; neither the lights' tool nor their reading is offered.
    /// </summary>
    [Test]
    public async Task ACameraWithNoLights_ListsItsSixTools_ItsPictures_AndItsHealth()
    {
        await using var device = await InMemoryDeviceHost.StartAsync(new PretendCamera());

        var tools = await device.Client.ListToolsAsync();
        var templates = await device.Client.ListResourceTemplatesAsync();
        var resources = await device.Client.ListResourcesAsync();

        string[] sixTools =
        [
            "camera_set_pan", "camera_set_tilt", "camera_capture_frame", "motion_get_presence", "thermal_get_hotspots",
            "audio_speak"
        ];
        string[] oneTemplate = ["camera_frame"];
        Assert.Multiple(() =>
        {
            Assert.That(tools.Select(tool => tool.Name), Is.EquivalentTo(sixTools));
            Assert.That(device.Client.ServerCapabilities.Resources, Is.Not.Null);
            Assert.That(templates.Select(template => template.Name).ToList(), Is.EqualTo(oneTemplate));
            Assert.That(resources.Select(resource => (resource.Name, resource.Uri)).ToList(),
                Is.EqualTo(new[] { ("health", "nagwag://health") }));
        });
    }

    /// <summary>
    /// The web host can be changed only from inside the service's own project and its tests: a program using the
    /// builder can't reach it, so it can't add a listener of its own.
    /// </summary>
    [Test]
    public void TheWebHostChange_IsNotPartOfThePublicApi()
    {
        var change = typeof(DeviceHostBuilder).GetMethod(
            nameof(DeviceHostBuilder.WithWebHost), BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(change?.IsAssembly, Is.True);
    }

    /// <summary>A change to the web host can't open an address either: the builder checks after it.</summary>
    [Test]
    public void AWebHostChangeThatGivesAnAddress_IsRefused()
    {
        var builder = CompleteCamera.Create(new PretendCamera())
            .WithWebHost(web => web.UseTestServer().UseSetting("urls", "http://0.0.0.0:5100"));
        var opening = new OpeningSettingHoles("urls");

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message, Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.OpeningSetting, opening)));
    }

    /// <summary>
    /// The camera's ranges are read as an option from the settings, each axis under its own keys, as any part of the
    /// service would ask.
    /// </summary>
    [Test]
    public async Task TheCameraRanges_AreAnOptionFromTheSettings()
    {
        string[] arguments = [.. RangeArguments(-10, 10), "--Camera:Tilt:MinDegrees=-5", "--Camera:Tilt:MaxDegrees=20"];
        await using var service = ServedInMemory(arguments, new PretendCamera());

        var options = service.Services.GetRequiredService<IOptions<CameraOptions>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(options.Pan.ToRange(), Is.EqualTo(new AngleRange(-10, 10)));
            Assert.That(options.Tilt.ToRange(), Is.EqualTo(new AngleRange(-5, 20)));
        });
    }

    /// <summary>
    /// A key under Camera: that no setting has stops the start, an old key that once set the range, a misspelt one on
    /// an axis, and one under a range the settings only work out, alike, so a narrowed range can't silently widen back
    /// to the camera's reach. The refusal names the key as far as the first name no setting has.
    /// </summary>
    [TestCase("--Camera:MinDegrees=-20", "Camera:MinDegrees")]
    [TestCase("--Camera:Tilt:Bogus=1", "Camera:Tilt:Bogus")]
    [TestCase("--Camera:Ranges:Tilt:MinDegrees=-5", "Camera:Ranges")]
    [TestCase("--Camera:Pan:Range:MaxDegrees=10", "Camera:Pan:Range")]
    public void AKeyUnderCameraThatNoSettingHas_StopsTheStart(string argument, string named)
    {
        var refusal = Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await using var service = ServedInMemory([argument], new PretendCamera());
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            await service.StartAsync();
        });

        Assert.That(refusal?.Message, Does.Contain(named));
    }

    /// <summary>A range whose lower end isn't below its higher end is refused, the same angle twice too.</summary>
    [TestCase(20, -20)]
    [TestCase(10, 10)]
    public async Task ACameraRangeTheWrongWayRound_IsRefused(int min, int max)
    {
        var backwards = new CameraRangeBackwardsHoles("pan", PanMinKey, min, PanMaxKey, max);
        var refusal = MessageText.Format(SettingsMessage.CameraRangeBackwards, backwards);

        var failures = await RefusalsAsync(RangeArguments(min, max), new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>
    /// A range that leaves out 0, the calibrated home the camera returns to, is refused, however near it ends.
    /// </summary>
    [TestCase(5, 30)]
    [TestCase(-30, -1)]
    public async Task ACameraRangeWithoutHome_IsRefused(int min, int max)
    {
        var withoutZero = new CameraRangeWithoutHomeHoles("pan", PanMinKey, min, PanMaxKey, max);
        var refusal = MessageText.Format(SettingsMessage.CameraRangeWithoutHome, withoutZero);

        var failures = await RefusalsAsync(RangeArguments(min, max), new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>Beside the refusal: a range that ends at 0, on either side, starts the service.</summary>
    [TestCase(0, 10)]
    [TestCase(-10, 0)]
    public async Task ACameraRangeEndingAtHome_Starts(int min, int max) =>
        Assert.That(await RefusalsAsync(RangeArguments(min, max), new PretendCamera()), Is.Null);

    /// <summary>A range wider than the camera turns is refused: settings may narrow its reach, not widen it.</summary>
    [TestCase(-35, 40)]
    [TestCase(-90, 35)]
    public async Task ACameraRangePastTheCamerasReach_IsRefused(int min, int max)
    {
        var camera = new PretendCamera();
        var reach = camera.Reach.Pan;
        var beyond = new CameraRangeBeyondReachHoles("pan", PanMinKey, min, PanMaxKey, max, reach.MinDegrees,
            reach.MaxDegrees);
        var refusal = MessageText.Format(SettingsMessage.CameraRangeBeyondReach, beyond);

        var failures = await RefusalsAsync(RangeArguments(min, max), camera);

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>
    /// A narrower range from the settings is the one the tool keeps; past it the camera stays put. The camera is in
    /// Detection, where a caller may pan.
    /// </summary>
    [Test]
    public async Task ANarrowerRange_IsTheOneTheToolKeeps()
    {
        var camera = new PretendCamera();
        await using var scenario = new CameraScenario(camera, RangeArguments(-10, 10));
        await scenario.StartInDetectionAsync();
        var pastLimit = new AimPastLimitHoles("pan", 20, -10, 10);
        var arguments = new Dictionary<string, object?> { ["degrees"] = 20 };

        var result = await scenario.Client.CallToolAsync("camera_set_pan", arguments);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result),
                Is.EqualTo(MessageText.Format(CameraToolMessage.AimPastLimit, pastLimit)));
            Assert.That(camera.Aim, Is.EqualTo(AimAngles.Home));
        });
    }

    /// <summary>
    /// With both ranges narrowed to -20 to 20 and the head left at pan 30 and tilt 30, in Alert, each move brings the
    /// axis it keeps inside its range in the same aim, and a pan past its range is refused with neither axis moving.
    /// </summary>
    [Test]
    public async Task AHeadLeftOutsideTheRanges_IsBroughtInsideByTheNextMove_AndNeverMovesOutward()
    {
        var camera = new PretendCamera();
        string[] narrowed = [.. RangeArguments(-20, 20), "--Camera:Tilt:MinDegrees=-20", "--Camera:Tilt:MaxDegrees=20"];
        await using var scenario = new CameraScenario(camera, narrowed);
        await scenario.StartInAlertAsync();
        await camera.AimAtAsync(new AimAngles(30, 30), CancellationToken.None);
        var pastLimit = new AimPastLimitHoles("pan", 25, -20, 20);

        await MoveAsync(scenario, DeviceTool.CameraSetPan, 10);
        var afterPan = camera.Aim;
        await camera.AimAtAsync(new AimAngles(30, 30), CancellationToken.None);
        await MoveAsync(scenario, DeviceTool.CameraSetTilt, 5);
        var afterTilt = camera.Aim;
        var refused = await MoveAsync(scenario, DeviceTool.CameraSetPan, 25);

        Assert.Multiple(() =>
        {
            Assert.That(afterPan, Is.EqualTo(new AimAngles(10, 20)));
            Assert.That(afterTilt, Is.EqualTo(new AimAngles(20, 5)));
            Assert.That(TextOf(refused), Is.EqualTo(MessageText.Format(CameraToolMessage.AimPastLimit, pastLimit)));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(20, 5)));
        });
    }

    /// <summary>The device's id is read as an option from the settings.</summary>
    [Test]
    public async Task TheDevicesId_IsAnOptionFromTheSettings()
    {
        await using var service = ServedInMemory(["--Device:Id=gate-camera"], new PretendCamera());

        var options = service.Services.GetRequiredService<IOptions<DeviceOptions>>().Value;

        Assert.That(options.Id, Is.EqualTo("gate-camera"));
    }

    /// <summary>With no id set, the default from appsettings.json is the device's id, and the service starts.</summary>
    [Test]
    public async Task TheDefaultDeviceId_StartsTheService()
    {
        await using var service = ServedInMemory([], new PretendCamera());
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);

        await service.StartAsync();

        Assert.That(service.Services.GetRequiredService<IOptions<DeviceOptions>>().Value.Id, Is.EqualTo("camera"));
    }

    /// <summary>A device id that isn't a plain name stops the start, and the refusal names the id.</summary>
    [TestCase("")]
    [TestCase("Gate-Camera")]
    [TestCase("gate camera")]
    [TestCase("gate/camera")]
    [TestCase("-gate")]
    [TestCase("gate-")]
    [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task ADeviceIdThatIsNotAPlainName_IsRefused(string id)
    {
        var notPlain = new DeviceIdNotPlainHoles(id);
        var refusal = MessageText.Format(SettingsMessage.DeviceIdNotPlain, notPlain);

        var failures = await RefusalsAsync([$"--Device:Id={id}"], new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>Beside the refusals: plain names, one letter long to 63, start the service.</summary>
    [TestCase("a")]
    [TestCase("gate-camera")]
    [TestCase("camera-2")]
    [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task ADeviceIdThatIsAPlainName_Starts(string id) =>
        Assert.That(await RefusalsAsync([$"--Device:Id={id}"], new PretendCamera()), Is.Null);

    /// <summary>The area the camera watches is read as an option from the settings.</summary>
    [Test]
    public async Task TheArea_IsAnOptionFromTheSettings()
    {
        await using var service = ServedInMemory(["--Device:Area=back-yard"], new PretendCamera());

        var options = service.Services.GetRequiredService<IOptions<DeviceOptions>>().Value;

        Assert.That(options.Area, Is.EqualTo("back-yard"));
    }

    /// <summary>A camera whose settings name no area doesn't start, and the refusal names the setting.</summary>
    [Test]
    public async Task NoArea_IsRefused()
    {
        var refusal = MessageText.Template(SettingsMessage.AreaMissing);

        var failures = await RefusalsAsync(["--Device:Area="], new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>An area that isn't a plain name stops the start, and the refusal names the area.</summary>
    [TestCase("Front-Yard")]
    [TestCase("front yard")]
    [TestCase("front_yard")]
    [TestCase("-yard")]
    [TestCase("yard-")]
    [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task AnAreaThatIsNotAPlainName_IsRefused(string area)
    {
        var notPlain = new AreaNotPlainHoles(area);
        var refusal = MessageText.Format(SettingsMessage.AreaNotPlain, notPlain);

        var failures = await RefusalsAsync([$"--Device:Area={area}"], new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>Beside the refusals: plain names, one letter long to 63, start the service.</summary>
    [TestCase("a")]
    [TestCase("front-yard")]
    [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task AnAreaThatIsAPlainName_Starts(string area) =>
        Assert.That(await RefusalsAsync([$"--Device:Area={area}"], new PretendCamera()), Is.Null);

    /// <summary>
    /// A controller setting past the radar's reach stops the start, and the refusal names the distance and the reach.
    /// </summary>
    [Test]
    public async Task AnInteractionDistancePastTheRadar_IsRefused()
    {
        var past = new InteractionPastRadarReachHoles("6", "5");
        var refusal = MessageText.Format(ControllerSettingsMessage.InteractionPastRadarReach, past);

        var failures = await RefusalsAsync(["--Controller:InteractionDistanceMetres=6"], new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>
    /// A sample period too slow for the motion sensor's hold stops the start, under the pretend sensor too, and the
    /// refusal names the period and the hold.
    /// </summary>
    [Test]
    public async Task ASamplePeriodPastTheMotionSensorsHold_IsRefused()
    {
        var pastTheHold = new SamplePeriodPastTheHoldHoles(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2));
        var refusal = MessageText.Format(ControllerSettingsMessage.SamplePeriodPastTheHold, pastTheHold);

        var failures = await RefusalsAsync(["--Controller:PresenceSamplePeriod=00:00:01"], new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>
    /// The service refreshes its register on a timer of its own, and offers the register as its health check.
    /// </summary>
    [Test]
    public async Task TheService_RefreshesItsRegister_AndOffersItAsItsHealthCheck()
    {
        await using var service = CameraWithoutTheThermalSensor().Build();
        var checks = service.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        Assert.Multiple(() =>
        {
            Assert.That(service.Services.GetServices<IHostedService>().OfType<HealthRefresher>().Count(),
                Is.EqualTo(1));
            Assert.That(checks.Select(check => check.Name), Is.EqualTo(new[] { RegisterHealthCheck.Name }));
        });
    }

    /// <summary>A refresh period the device's clock can't make stops the start, and the refusal names it.</summary>
    [Test]
    public async Task ARefreshPeriodTheClockCantMake_IsRefused()
    {
        var outside = new RefreshPeriodOutsideLimitsHoles(TimeSpan.Zero, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(HealthSettingsMessage.RefreshPeriodOutsideLimits, outside);

        var failures = await RefusalsAsync(["--Health:RefreshPeriod=00:00:00"], new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>A camera given every part but the thermal sensor, served in memory.</summary>
    private static DeviceHostBuilder CameraWithoutTheThermalSensor() =>
        DeviceHostBuilder.Create(DeviceProfile.Camera, CompleteCamera.Arguments([]))
            .WithCamera(new PretendCamera())
            .WithPresenceSensor(new PretendPresenceSensor())
            .WithSpeaker(new PretendSpeaker())
            .WithEventFlow(new PretendEventFlow())
            .WithWebHost(web => web.UseTestServer());

    /// <summary>The service on this camera with these arguments, built to serve in memory but not started.</summary>
    private static DeviceHost ServedInMemory(string[] args, ICamera camera) =>
        CompleteCamera.Create(camera, args).WithWebHost(web => web.UseTestServer()).Build();

    /// <summary>Why the options refused the service as it was built or started, or nothing when it started.</summary>
    private static async Task<IEnumerable<string>?> RefusalsAsync(string[] args, ICamera camera)
    {
        try
        {
            await using var service = ServedInMemory(args, camera);
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            await service.StartAsync();
            return null;
        }
        catch (OptionsValidationException refused)
        {
            return refused.Failures;
        }
    }

    /// <summary>Calls one of the camera's two moves with an angle, as the brain would.</summary>
    private static async Task<CallToolResult> MoveAsync(CameraScenario scenario, DeviceTool move, int degrees)
    {
        var arguments = new Dictionary<string, object?> { ["degrees"] = degrees };
        return await scenario.Client.CallToolAsync(move.Wire(), arguments).AsTask().WaitAsync(CameraScenario.Patience);
    }

    /// <summary>The program's arguments that set the camera's pan range.</summary>
    private static string[] RangeArguments(int min, int max) =>
        [$"--{PanMinKey}={min}", $"--{PanMaxKey}={max}"];

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}

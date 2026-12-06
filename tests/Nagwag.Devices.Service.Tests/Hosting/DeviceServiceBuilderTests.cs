using System.Reflection;
using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The builder serves the tools of the parts it is given and refuses one given none, and before anything is built a
/// setting that would give the service an address. The camera's range is an option, refused when it runs backwards
/// or is wider than the camera turns; a narrower one is the one the tool keeps.
/// </summary>
public class DeviceServiceBuilderTests
{
    /// <summary>
    /// An address supplied on purpose, as an endpoint (the key Kestrel__Endpoints__External__Url sets) or as urls
    /// (the key ASPNETCORE_URLS and --urls set), is refused, naming the key.
    /// </summary>
    [TestCase("--Kestrel:Endpoints:External:Url=http://0.0.0.0:5100", "Kestrel:Endpoints:External:Url")]
    [TestCase("--urls=http://0.0.0.0:5100", "urls")]
    public void AnAddressInTheSettings_IsRefused_NamingTheKey(string argument, string key)
    {
        var builder = DeviceServiceBuilder.Create([argument]).WithCamera(new PretendCamera());
        var opening = new OpeningSettingHoles(key);

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message, Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.OpeningSetting, opening)));
    }

    /// <summary>A builder given no part at all is refused: the service would have nothing to serve.</summary>
    [Test]
    public void ABuilderWithNoParts_IsRefused_SayingItHasNoPartToServe()
    {
        var builder = DeviceServiceBuilder.Create([]);

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message, Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoParts)));
        Assert.That(refused.Message, Does.StartWith("The device service was built with no part to serve."));
    }

    /// <summary>A service given only a presence sensor serves only its tool, and declares no resources.</summary>
    [Test]
    public async Task AServiceWithOnlyAPresenceSensor_ListsOnlyItsTool_AndNoResources()
    {
        await using var device =
            await InMemoryDeviceService.StartAsync(parts => parts.WithPresenceSensor(new PretendPresenceSensor()));

        var tools = await device.Client.ListToolsAsync();

        Assert.That(tools.Select(tool => tool.Name), Is.EqualTo(new[] { "motion_get_presence" }));
        Assert.That(device.Client.ServerCapabilities.Resources, Is.Null);
    }

    /// <summary>A service given only a speaker, as the wall disc will be, serves only its one tool.</summary>
    [Test]
    public async Task AServiceWithOnlyASpeaker_ListsOnlyAudioSpeak()
    {
        await using var device =
            await InMemoryDeviceService.StartAsync(parts => parts.WithSpeaker(new PretendSpeaker()));

        var tools = await device.Client.ListToolsAsync();

        Assert.That(tools.Select(tool => tool.Name), Is.EqualTo(new[] { "audio_speak" }));
        Assert.That(device.Client.ServerCapabilities.Resources, Is.Null);
    }

    /// <summary>A service given only a camera serves the camera's two tools, as before.</summary>
    [Test]
    public async Task AServiceWithOnlyACamera_ListsTheCamerasTwoTools()
    {
        await using var device = await InMemoryDeviceService.StartAsync(new PretendCamera());

        var tools = await device.Client.ListToolsAsync();

        Assert.That(tools.Select(tool => tool.Name),
            Is.EquivalentTo(new[] { "camera_set_pan", "camera_capture_frame" }));
    }

    /// <summary>
    /// The web host can be changed only from inside the service's own project and its tests: a program using the
    /// builder can't reach it, so it can't add a listener of its own.
    /// </summary>
    [Test]
    public void TheWebHostChange_IsNotPartOfThePublicApi()
    {
        var change = typeof(DeviceServiceBuilder).GetMethod(
            nameof(DeviceServiceBuilder.WithWebHost), BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(change?.IsAssembly, Is.True);
    }

    /// <summary>A change to the web host can't open an address either: the builder checks after it.</summary>
    [Test]
    public void AWebHostChangeThatGivesAnAddress_IsRefused()
    {
        var builder = DeviceServiceBuilder.Create([])
            .WithCamera(new PretendCamera())
            .WithWebHost(web => web.UseTestServer().UseSetting("urls", "http://0.0.0.0:5100"));
        var opening = new OpeningSettingHoles("urls");

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message, Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.OpeningSetting, opening)));
    }

    /// <summary>
    /// The camera's range is read as an option from the settings, as any part of the service would ask.
    /// </summary>
    [Test]
    public async Task TheCameraRange_IsAnOptionFromTheSettings()
    {
        await using var service = ServedInMemory(RangeArguments(-10, 10), new PretendCamera());

        var options = service.Services.GetRequiredService<IOptions<CameraOptions>>().Value;

        Assert.Multiple(() =>
        {
            Assert.That(options.MinDegrees, Is.EqualTo(-10));
            Assert.That(options.MaxDegrees, Is.EqualTo(10));
        });
    }

    /// <summary>A range whose left end isn't left of its right end is refused, the same angle twice too.</summary>
    [TestCase(20, -20)]
    [TestCase(10, 10)]
    public async Task ACameraRangeTheWrongWayRound_IsRefused(int min, int max)
    {
        var backwards = new CameraRangeBackwardsHoles(min, max);
        var refusal = MessageText.Format(DeviceServiceStartMessage.CameraRangeBackwards, backwards);

        var failures = await RefusalsAsync(RangeArguments(min, max), new PretendCamera());

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>A range wider than the camera turns is refused: settings may narrow its reach, not widen it.</summary>
    [TestCase(-35, 40)]
    [TestCase(-90, 35)]
    public async Task ACameraRangePastTheCamerasReach_IsRefused(int min, int max)
    {
        var camera = new PretendCamera();
        var beyond = new CameraRangeBeyondReachHoles(min, max, camera.Reach.MinDegrees, camera.Reach.MaxDegrees);
        var refusal = MessageText.Format(DeviceServiceStartMessage.CameraRangeBeyondReach, beyond);

        var failures = await RefusalsAsync(RangeArguments(min, max), camera);

        Assert.That(failures, Is.EqualTo(new[] { refusal }));
    }

    /// <summary>A narrower range from the settings is the one the tool keeps; past it the camera stays put.</summary>
    [Test]
    public async Task ANarrowerRange_IsTheOneTheToolKeeps()
    {
        var camera = new PretendCamera();
        await using var device = await InMemoryDeviceService.StartAsync(camera, RangeArguments(-10, 10));
        var pastLimit = new PanPastLimitHoles(20, -10, 10);
        var arguments = new Dictionary<string, object?> { ["degrees"] = 20 };

        var result = await device.Client.CallToolAsync("camera_set_pan", arguments);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(TextOf(result),
                Is.EqualTo(MessageText.Format(CameraToolMessage.PanPastLimit, pastLimit)));
            Assert.That(camera.Degrees, Is.Zero);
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
        InMemoryDeviceService.TellAddresses(service, InMemoryDeviceService.LoopbackAddresses);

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
        var refusal = MessageText.Format(DeviceServiceStartMessage.DeviceIdNotPlain, notPlain);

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

    /// <summary>The service on this camera with these arguments, built to serve in memory but not started.</summary>
    private static DeviceService ServedInMemory(string[] args, ICamera camera) =>
        DeviceServiceBuilder.Create(args).WithCamera(camera).WithWebHost(web => web.UseTestServer()).Build();

    /// <summary>Why the options refused the service as it was built or started, or nothing when it started.</summary>
    private static async Task<IEnumerable<string>?> RefusalsAsync(string[] args, ICamera camera)
    {
        try
        {
            await using var service = ServedInMemory(args, camera);
            InMemoryDeviceService.TellAddresses(service, InMemoryDeviceService.LoopbackAddresses);
            await service.StartAsync();
            return null;
        }
        catch (OptionsValidationException refused)
        {
            return refused.Failures;
        }
    }

    /// <summary>The program's arguments that set the camera's range.</summary>
    private static string[] RangeArguments(int min, int max) =>
        [$"--Camera:MinDegrees={min}", $"--Camera:MaxDegrees={max}"];

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}

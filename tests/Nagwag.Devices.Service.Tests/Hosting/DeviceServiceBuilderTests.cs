using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages;
using Nagwag.Devices.Service.Messages.Holes;

namespace Nagwag.Devices.Service.Tests.Hosting;

/// <summary>
/// The builder refuses, before anything is built, a setting that would give the service an address, a web host
/// change that would, and a camera range set the wrong way round or wider than the camera turns. A narrower range
/// is the one the tool keeps.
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

    /// <summary>A builder given no camera is refused: the service would have nothing to serve.</summary>
    [Test]
    public void ABuilderWithNoCamera_IsRefused()
    {
        var builder = DeviceServiceBuilder.Create([]);

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message, Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoCamera)));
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

    /// <summary>A range whose left end isn't left of its right end is refused, the same angle twice too.</summary>
    [TestCase(20, -20)]
    [TestCase(10, 10)]
    public void ACameraRangeTheWrongWayRound_IsRefused(int min, int max)
    {
        var builder = DeviceServiceBuilder.Create(RangeArguments(min, max)).WithCamera(new PretendCamera());
        var backwards = new CameraRangeBackwardsHoles(min, max);

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.CameraRangeBackwards, backwards)));
    }

    /// <summary>A range wider than the camera turns is refused: settings may narrow its reach, not widen it.</summary>
    [TestCase(-35, 40)]
    [TestCase(-90, 35)]
    public void ACameraRangePastTheCamerasReach_IsRefused(int min, int max)
    {
        var camera = new PretendCamera();
        var builder = DeviceServiceBuilder.Create(RangeArguments(min, max)).WithCamera(camera);
        var beyond = new CameraRangeBeyondReachHoles(min, max, camera.Reach.MinDegrees, camera.Reach.MaxDegrees);

        var refused = Assert.Throws<InvalidOperationException>(() => builder.Build());

        Assert.That(refused.Message,
            Is.EqualTo(MessageText.Format(DeviceServiceStartMessage.CameraRangeBeyondReach, beyond)));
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
                Is.EqualTo(MessageText.Format(DeviceServiceToolMessage.PanPastLimit, pastLimit)));
            Assert.That(camera.Degrees, Is.Zero);
        });
    }

    /// <summary>The program's arguments that set the camera's range.</summary>
    private static string[] RangeArguments(int min, int max) =>
        [$"--Camera:MinDegrees={min}", $"--Camera:MaxDegrees={max}"];

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}

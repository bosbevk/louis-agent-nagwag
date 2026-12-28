using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes.Stills;
using Nagwag.Devices.Service.Settings.Stills;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Settings.Stills;

/// <summary>
/// The still's settings are held to the camera's own limits, a refusal naming the key, and the service checks them as
/// it starts, on the pretend camera too, so a misspelt or impossible one is found long before the bench.
/// </summary>
public sealed class CameraStillOptionsValidatorTests
{
    /// <summary>One setting outside the camera's limits at a time, by its name.</summary>
    private static IEnumerable<TestCaseData> OneOutside()
    {
        yield return Outside(nameof(CameraStillOptions.Width), new CameraStillOptions { Width = 0 });
        yield return Outside(nameof(CameraStillOptions.Height), new CameraStillOptions { Height = 2593 });
        yield return Outside(nameof(CameraStillOptions.Quality), new CameraStillOptions { Quality = 101 });
        yield return Outside(nameof(CameraStillOptions.JpegCapBytes),
            new CameraStillOptions { JpegCapBytes = 8 * 1024 * 1024 + 1 });
        yield return Outside(nameof(CameraStillOptions.WarmTimeout),
            new CameraStillOptions { WarmTimeout = TimeSpan.FromSeconds(31) });
        yield return Outside(nameof(CameraStillOptions.ColdTimeout),
            new CameraStillOptions { ColdTimeout = TimeSpan.FromSeconds(1) });
        yield return Outside(nameof(CameraStillOptions.Settle),
            new CameraStillOptions { Settle = TimeSpan.FromSeconds(4) });
        yield return Outside(nameof(CameraStillOptions.LensDioptres), new CameraStillOptions { LensDioptres = 11 });
        yield return Outside(nameof(CameraStillOptions.FocusSettle),
            new CameraStillOptions { FocusSettle = TimeSpan.FromSeconds(4) });
        yield return Outside(nameof(CameraStillOptions.FocusTimeout),
            new CameraStillOptions { FocusTimeout = TimeSpan.FromSeconds(4) });
    }

    /// <summary>
    /// A time for the search left as <c>null</c> in a settings file is read as none, which finds nothing, so it is
    /// refused naming its key.
    /// </summary>
    [Test]
    public void ANullFocusSettle_IsRefused_NamingItsKey()
    {
        using var file = new MemoryStream("""{ "CameraStill": { "FocusSettle": null } }"""u8.ToArray());
        var configuration = new ConfigurationBuilder().AddJsonStream(file).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        CameraStillOptions.AddTo(services);
        var options = services.BuildServiceProvider().GetRequiredService<IOptions<CameraStillOptions>>().Value;

        Assert.That(Validate(options).Failures, Is.EqualTo(new[] { RefusalOf("CameraStill:FocusSettle") }));
    }

    /// <summary>A setting outside the camera's limits is refused, naming its key.</summary>
    [TestCaseSource(nameof(OneOutside))]
    public void ASettingOutsideTheLimits_IsRefused_NamingItsKey(string setting, CameraStillOptions options)
    {
        var result = Validate(options);

        Assert.That(result.Failures, Is.EqualTo(new[] { RefusalOf($"CameraStill:{setting}") }));
    }

    /// <summary>The settings' own defaults pass, and so does full resolution with the time it needs.</summary>
    [Test]
    public void TheDefaults_AndFullResolution_Pass()
    {
        var full = new CameraStillOptions
        {
            Width = 4608,
            Height = 2592,
            JpegCapBytes = 8 * 1024 * 1024,
            WarmTimeout = TimeSpan.FromSeconds(8),
            ColdTimeout = TimeSpan.FromSeconds(10)
        };

        Assert.Multiple(() =>
        {
            Assert.That(Validate(new CameraStillOptions()).Succeeded, Is.True);
            Assert.That(Validate(full).Succeeded, Is.True);
        });
    }

    /// <summary>
    /// A still's setting stops the start when it is outside the limits or misspelt, naming it.
    /// </summary>
    [TestCase("--CameraStill:Width=4609", "CameraStill:Width")]
    [TestCase("--CameraStill:Width=1535", "CameraStill:Width")]
    [TestCase("--CameraStill:Height=865", "CameraStill:Height")]
    [TestCase("--CameraStill:Widht=1536", "CameraStill:Widht")]
    [TestCase("--CameraStill:Mounting=Sideways", "CameraStill:Mounting")]
    [TestCase("--CameraStill:Mounting=0", "CameraStill:Mounting")]
    [TestCase("--CameraStill:Mounting=1", "CameraStill:Mounting")]
    [TestCase("--CameraStill:Mounting=7", "CameraStill:Mounting")]
    [TestCase("--CameraStill:Mounting=", "CameraStill:Mounting")]
    [TestCase("--CameraStill:Mounting=  ", "CameraStill:Mounting")]
    public async Task ABadStillSetting_StopsTheStart_NamingIt(string argument, string named) =>
        Assert.That(await RefusalOfAStartAsync(argument), Does.Contain(named));

    /// <summary>
    /// A still's setting written under the camera's own section stops the start, naming it: the camera's ranges are
    /// checked against the camera, so what the camera is made from can never sit beside them.
    /// </summary>
    [Test]
    public async Task AStillSettingUnderCamera_StopsTheStart_NamingTheKey() =>
        Assert.That(await RefusalOfAStartAsync("--Camera:Still:Width=1"), Does.Contain("Camera:Still"));

    /// <summary>Beside the refusals: a still's setting inside the limits starts the service.</summary>
    [Test]
    public async Task AGoodStillSetting_Starts() =>
        Assert.That(await RefusalOfAStartAsync("--CameraStill:Width=4608"), Is.Empty);

    /// <summary>One case, told by the setting it puts outside.</summary>
    private static TestCaseData Outside(string setting, CameraStillOptions options) =>
        new TestCaseData(setting, options).SetArgDisplayNames(setting);

    /// <summary>The words a setting outside the limits is refused with.</summary>
    private static string RefusalOf(string key)
    {
        var outside = new StillSettingOutsideLimitsHoles(key);
        return MessageText.Format(SettingsMessage.StillSettingOutsideLimits, outside);
    }

    /// <summary>Checks the options as the service would, by the limits the real camera has.</summary>
    private static ValidateOptionsResult Validate(CameraStillOptions options) =>
        new CameraStillOptionsValidator(RpicamLimits.Provisional).Validate(Options.DefaultName, options);

    /// <summary>
    /// The words a pretend camera's service refused this argument with, as it was built or as it started, or none when
    /// it started.
    /// </summary>
    private static async Task<string> RefusalOfAStartAsync(string argument)
    {
        try
        {
            await using var service = CompleteCamera.Create(new PretendCamera(), argument)
                .WithWebHost(web => web.UseTestServer())
                .Build();
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            await service.StartAsync();
            return "";
        }
        catch (Exception refused)
        {
            return refused.Message;
        }
    }
}

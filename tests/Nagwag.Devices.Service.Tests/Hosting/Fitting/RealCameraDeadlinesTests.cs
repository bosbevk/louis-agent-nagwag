using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Fitting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes.Stills;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting;

/// <summary>
/// A real camera's two deadlines each outlast the longest still that runs under them, the capture's a warm one and the
/// qualification's the cold one, or the start is refused naming both settings. A pretend camera is held to neither.
/// </summary>
public sealed class RealCameraDeadlinesTests
{
    /// <summary>How long a start or a stop may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// A warm still of 8 s, with the 2 s a stuck one takes to be cleaned up, reaches the capture's 10 s exactly, and a
    /// deadline it only equals is refused.
    /// </summary>
    [Test]
    public async Task AWarmStillThatOutlastsTheCaptureDeadline_StopsTheStart()
    {
        var outlasts = new StillOutlastsDeadlineHoles("Camera:CaptureDeadline", TimeSpan.FromSeconds(10),
            "CameraStill:WarmTimeout", TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(10));

        var refusal = await RefusalOfAStartAsync(RealCamera("--CameraStill:WarmTimeout=00:00:08"));

        Assert.Multiple(() =>
        {
            Assert.That(refusal,
                Does.Contain(MessageText.Format(SettingsMessage.StillOutlastsDeadline, outlasts)));
            Assert.That(refusal.ReplaceLineEndings(" "),
                Does.Contain(Ending("Raise Camera:CaptureDeadline or lower CameraStill:WarmTimeout.")));
        });
    }

    /// <summary>
    /// A cold still of 8 s, with the 2 s a stuck one takes to be cleaned up, reaches the qualification's 10 s exactly,
    /// and a deadline it only equals is refused.
    /// </summary>
    [Test]
    public async Task AColdStillThatOutlastsTheQualification_StopsTheStart()
    {
        var outlasts = new StillOutlastsDeadlineHoles("Qualification:Deadline", TimeSpan.FromSeconds(10),
            "CameraStill:ColdTimeout", TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(10));

        var refusal = await RefusalOfAStartAsync(RealCamera("--CameraStill:ColdTimeout=00:00:08"));

        Assert.Multiple(() =>
        {
            Assert.That(refusal,
                Does.Contain(MessageText.Format(SettingsMessage.StillOutlastsDeadline, outlasts)));
            Assert.That(refusal.ReplaceLineEndings(" "),
                Does.Contain(Ending("Raise Qualification:Deadline or lower CameraStill:ColdTimeout.")));
        });
    }

    /// <summary>Beside the refusals: a still a millisecond under its deadline starts.</summary>
    [TestCase("--CameraStill:WarmTimeout=00:00:07.999")]
    [TestCase("--CameraStill:ColdTimeout=00:00:07.999")]
    public async Task AStillJustInsideItsDeadline_Starts(string argument) =>
        Assert.That(await RefusalOfAStartAsync(RealCamera(argument)), Is.Empty);

    /// <summary>
    /// A cold still longer than the capture's deadline starts, once the qualification has the time for it, since no
    /// capture is let in before the start's own still has warmed the camera.
    /// </summary>
    [Test]
    public async Task ALongColdStill_LeavesTheCaptureDeadlineAlone()
    {
        var builder = RealCamera("--CameraStill:ColdTimeout=00:00:12", "--Qualification:Deadline=00:00:15");

        Assert.That(await RefusalOfAStartAsync(builder), Is.Empty);
    }

    /// <summary>
    /// A pretend camera, which never takes the time a real still may, starts with both deadlines under it.
    /// </summary>
    [Test]
    public async Task APretendCamera_IsHeldToNeitherCheck()
    {
        var builder = CompleteCamera.Create(new PretendCamera(), "--Qualification:Deadline=00:00:00.200",
            "--Camera:CaptureDeadline=00:00:01");

        Assert.That(await RefusalOfAStartAsync(builder), Is.Empty);
    }

    /// <summary>
    /// The numbers the program ships suit a real camera, though no pretend one's start ever checks them.
    /// </summary>
    [Test]
    public void TheShippedNumbers_SuitARealCamera()
    {
        // The program's own appsettings.json, which the build puts beside the tests as it does beside the program.
        var shipped = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"))
            .Build();
        var still = shipped.GetRequiredSection(CameraStillOptions.Section).Get<CameraStillOptions>()!;
        var camera = shipped.GetRequiredSection(CameraOptions.Section).Get<CameraOptions>()!;
        var qualification = shipped.GetRequiredSection(QualificationOptions.Section).Get<QualificationOptions>()!;
        var deadlines = new RealCameraDeadlinesValidator(Options.Create(still), RpicamLimits.Provisional);

        Assert.Multiple(() =>
        {
            Assert.That(deadlines.Validate(Options.DefaultName, camera).Failures, Is.Null);
            Assert.That(deadlines.Validate(Options.DefaultName, qualification).Failures, Is.Null);
        });
    }

    /// <summary>
    /// How a refusal ends, on one line and written out here so the words can't change unseen: why it was refused, then
    /// the way out.
    /// </summary>
    private static string Ending(string wayOut) =>
        $"""
         The deadline must be longer than that, or a working camera would be marked down, so the device service did
         not start. {wayOut}
         """.ReplaceLineEndings(" ");

    /// <summary>A complete camera on the real driver, made by its factory over pretend hardware.</summary>
    private static DeviceHostBuilder RealCamera(params string[] args) =>
        CompleteCamera.Create(new PretendCamera(), args)
            .WithCamera(inputs => new CameraDriver(inputs.Hardware, inputs.Journal, inputs.Time))
            .WithCameraHardware(() => new PretendCameraHardware());

    /// <summary>
    /// All that was said as this service refused to be built or to start, or nothing when it started and then stopped
    /// clean: a refusal may come more than once, or inside another.
    /// </summary>
    private static async Task<string> RefusalOfAStartAsync(DeviceHostBuilder builder)
    {
        try
        {
            await using var service = builder.WithWebHost(web => web.UseTestServer()).Build();
            InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
            var started = service.Services.GetRequiredService<StartupSignal>()
                .WaitUntilOpenAsync(CancellationToken.None);

            // A refused start ends the run by itself; one that opens is asked to stop, so nothing outlives the test.
            var running = service.RunAsync();
            await Task.WhenAny(started, running).WaitAsync(Patience);
            service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
            await running.WaitAsync(Patience);
            return "";
        }
        catch (Exception refused)
        {
            return refused.ToString();
        }
    }
}

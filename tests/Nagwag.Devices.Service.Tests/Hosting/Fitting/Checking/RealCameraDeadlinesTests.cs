using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Fitting.Checking;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Messages.Settings;
using Nagwag.Devices.Service.Messages.Settings.Holes.Stills;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Stills;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting.Checking;

/// <summary>
/// A real camera's three deadlines each outlast what runs under them, or the start is refused: the capture's a still of
/// any kind, the qualification's the cold one with the waits before it, and the stop's the longest of the three with
/// the end of the watch over the camera's heat. A pretend camera is held to none.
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
    /// A still that looks for focus runs under the capture's deadline too, so 8 s for one is refused the same way,
    /// naming its own time and never the usual still's, also when that one is only just short enough.
    /// </summary>
    [TestCase("--CameraStill:WarmTimeout=00:00:05")]
    [TestCase("--CameraStill:WarmTimeout=00:00:07.999")]
    public async Task AFocusedStillThatOutlastsTheCaptureDeadline_StopsTheStart_NamingItsOwnTime(string warm)
    {
        var outlasts = new StillOutlastsDeadlineHoles("Camera:CaptureDeadline", TimeSpan.FromSeconds(10),
            "CameraStill:FocusTimeout", TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(10));

        var refusal = await RefusalOfAStartAsync(RealCamera(warm, "--CameraStill:FocusTimeout=00:00:08"));

        Assert.Multiple(() =>
        {
            Assert.That(refusal,
                Does.Contain(MessageText.Format(SettingsMessage.StillOutlastsDeadline, outlasts)));
            Assert.That(refusal.ReplaceLineEndings(" "),
                Does.Contain(Ending("Raise Camera:CaptureDeadline or lower CameraStill:FocusTimeout.")));
        });
    }

    /// <summary>
    /// After a start that was too hot, the camera's first still is a trial under the capture's deadline. So a cold
    /// still of 8 s is refused the same way, naming its own time, though the start and the stop have the time for it.
    /// </summary>
    [Test]
    public async Task AColdStillThatOutlastsTheCaptureDeadline_StopsTheStart()
    {
        var outlasts = new StillOutlastsDeadlineHoles("Camera:CaptureDeadline", TimeSpan.FromSeconds(10),
            "CameraStill:ColdTimeout", TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(10));

        var refusal = await RefusalOfAStartAsync(RealCamera("--CameraStill:ColdTimeout=00:00:08",
            "--Qualification:Deadline=00:00:22", "--OrderlyStop:Deadline=00:00:17"));

        Assert.That(refusal, Does.Contain(MessageText.Format(SettingsMessage.StillOutlastsDeadline, outlasts)));
    }

    /// <summary>
    /// A cold still of 8 s, with the 2 s the first reading of the Pi may take, the 5 s the first still may wait for an
    /// older camera program and the 2 s a stuck one takes to be cleaned up, reaches the qualification's 17 s exactly,
    /// and a deadline it only equals is refused. The capture's deadline has the time for it, so it isn't the one.
    /// </summary>
    [Test]
    public async Task AColdStillThatOutlastsTheQualification_StopsTheStart()
    {
        var outlasts = new FirstStillOutlastsStartHoles("Qualification:Deadline", TimeSpan.FromSeconds(17),
            "CameraStill:ColdTimeout", TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(17));

        var refusal = await RefusalOfAStartAsync(RealCamera("--CameraStill:ColdTimeout=00:00:08",
            "--Camera:CaptureDeadline=00:00:11"));

        Assert.That(refusal, Does.Contain(MessageText.Format(SettingsMessage.FirstStillOutlastsStart, outlasts)));
    }

    /// <summary>
    /// A start's deadline that only equals the 16 s its first still may take, the first reading of the Pi and the wait
    /// for an older camera program included, is refused, naming both settings.
    /// </summary>
    [Test]
    public async Task AQualificationDeadlineOfSixteenSeconds_StopsTheStart()
    {
        var refusal = await RefusalOfAStartAsync(RealCamera("--Qualification:Deadline=00:00:16"));

        Assert.That(refusal.ReplaceLineEndings(" "), Does.Contain(
            """
            The setting Qualification:Deadline is 00:00:16, and the real camera may need up to 00:00:16 for its first
            still: the wait for the first reading of how warm the Pi is, then the wait for an older camera program to
            go, then CameraStill:ColdTimeout, which is 00:00:07, and then the time a stuck still takes to be cleaned up.
            The deadline must be longer than that, or a working camera would be marked down, so the device service did
            not start. Raise Qualification:Deadline or lower CameraStill:ColdTimeout.
            """.ReplaceLineEndings(" ")));
    }

    /// <summary>Beside the refusal: a start's deadline the shortest step longer starts.</summary>
    [Test]
    public async Task AQualificationDeadlineJustOverSixteenSeconds_Starts() =>
        Assert.That(await RefusalOfAStartAsync(RealCamera("--Qualification:Deadline=00:00:16.0000001")), Is.Empty);

    /// <summary>Beside the refusals: a still a millisecond under its deadline starts.</summary>
    [TestCase("--CameraStill:WarmTimeout=00:00:07.999")]
    [TestCase("--CameraStill:ColdTimeout=00:00:07.999")]
    [TestCase("--CameraStill:FocusTimeout=00:00:07")]
    [TestCase("--CameraStill:FocusTimeout=00:00:07.999")]
    public async Task AStillJustInsideItsDeadline_Starts(string argument) =>
        Assert.That(await RefusalOfAStartAsync(RealCamera(argument)), Is.Empty);

    /// <summary>
    /// A stop's deadline that only equals the 11 s it may take is refused, naming the setting: a still's own 7, the 2 a
    /// stuck one takes to be cleaned up, and the 2 the watch over its heat has to end.
    /// </summary>
    [Test]
    public async Task AStopDeadlineOfElevenSeconds_StopsTheStart()
    {
        var refusal = await RefusalOfAStartAsync(RealCamera("--OrderlyStop:Deadline=00:00:11"));

        Assert.That(refusal.ReplaceLineEndings(" "), Does.Contain(
            """
            The setting OrderlyStop:Deadline is 00:00:11, and a real camera's stop may need up to 00:00:11 for a still
            under way to end, or to be cleaned up if it is stuck, and then for the watch over its heat to end. The
            deadline must be longer than that, or a camera still being cleaned up would be reported as a failed stop, so
            the device service did not start. Raise OrderlyStop:Deadline.
            """.ReplaceLineEndings(" ")));
    }

    /// <summary>Beside the refusal: a stop's deadline the shortest step longer starts.</summary>
    [Test]
    public async Task AStopDeadlineJustOverElevenSeconds_Starts() =>
        Assert.That(await RefusalOfAStartAsync(RealCamera("--OrderlyStop:Deadline=00:00:11.0000001")), Is.Empty);

    /// <summary>
    /// The stop waits for whichever still is under way, so the longest of the three kinds decides: 7.5 s for any one of
    /// them, with the 2 s of the clean-up and the 2 s of the watch, reaches a deadline of 11.5 s exactly, and is
    /// refused.
    /// </summary>
    [TestCase("WarmTimeout")]
    [TestCase("ColdTimeout")]
    [TestCase("FocusTimeout")]
    public async Task AStopDeadline_IsHeldAboveTheLongestStillOfAnyKind(string longest)
    {
        // The other two kinds are shorter, so only the one named can bring the refusal. A search of 1 s lets a still
        // that looks for focus be as short as the others.
        string[] kinds = ["WarmTimeout", "ColdTimeout", "FocusTimeout"];
        var times = kinds.Select(kind => $"--CameraStill:{kind}=00:00:0{(kind == longest ? "7.5" : "5")}");

        var refusal = await RefusalOfAStartAsync(RealCamera(
            [.. times, "--CameraStill:FocusSettle=00:00:01", "--OrderlyStop:Deadline=00:00:11.5"]));

        Assert.That(refusal.ReplaceLineEndings(" "), Does.Contain(
            """
            The setting OrderlyStop:Deadline is 00:00:11.5000000, and a real camera's stop may need up to
            00:00:11.5000000 for a still under way to end
            """.ReplaceLineEndings(" ")));
    }

    /// <summary>
    /// A pretend camera, which never takes the time a real still may, starts with every deadline under it.
    /// </summary>
    [Test]
    public async Task APretendCamera_IsHeldToNoneOfTheChecks()
    {
        var builder = CompleteCamera.Create(new PretendCamera(), "--Qualification:Deadline=00:00:00.200",
            "--Camera:CaptureDeadline=00:00:01", "--OrderlyStop:Deadline=00:00:01");

        Assert.That(await RefusalOfAStartAsync(builder), Is.Empty);
    }

    /// <summary>
    /// The numbers the program ships suit a real camera, though no pretend one's start ever checks them.
    /// </summary>
    [Test]
    public void TheShippedNumbers_SuitARealCamera()
    {
        var shipped = ReadTheShippedSettings();
        var still = shipped.GetRequiredSection(CameraStillOptions.Section).Get<CameraStillOptions>()!;
        var camera = shipped.GetRequiredSection(CameraOptions.Section).Get<CameraOptions>()!;
        var qualification = shipped.GetRequiredSection(QualificationOptions.Section).Get<QualificationOptions>()!;
        var stop = shipped.GetRequiredSection(OrderlyStopOptions.Section).Get<OrderlyStopOptions>()!;
        var deadlines = new RealCameraDeadlinesValidator(Options.Create(still), RpicamLimits.Provisional);

        Assert.Multiple(() =>
        {
            Assert.That(deadlines.Validate(Options.DefaultName, camera).Failures, Is.Null);
            Assert.That(deadlines.Validate(Options.DefaultName, qualification).Failures, Is.Null);
            Assert.That(deadlines.Validate(Options.DefaultName, stop).Failures, Is.Null);
        });
    }

    /// <summary>
    /// The start has 17 seconds and the stop 12, in the settings the program ships and in the code alike, so a missing
    /// line in the file changes neither.
    /// </summary>
    [Test]
    public void TheStartAndTheStop_HaveTheSameTimeInTheFileAsInTheCode()
    {
        var shipped = ReadTheShippedSettings();
        var start = shipped.GetRequiredSection(QualificationOptions.Section).Get<QualificationOptions>()!;
        var stop = shipped.GetRequiredSection(OrderlyStopOptions.Section).Get<OrderlyStopOptions>()!;

        var (seventeen, twelve) = (TimeSpan.FromSeconds(17), TimeSpan.FromSeconds(12));
        Assert.Multiple(() =>
        {
            Assert.That((start.Deadline, stop.Deadline), Is.EqualTo((seventeen, twelve)), "in the file");
            Assert.That((new QualificationOptions().Deadline, new OrderlyStopOptions().Deadline),
                Is.EqualTo((seventeen, twelve)), "in the code");
        });
    }

    /// <summary>
    /// The program's own appsettings.json, which the build puts beside the tests as it does beside the program.
    /// </summary>
    private static IConfigurationRoot ReadTheShippedSettings() =>
        new ConfigurationBuilder().AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json")).Build();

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
        CompleteCamera.Create(PretendCamera.WithoutMotors(), args)
            .WithCamera(inputs => new CameraDriver(inputs.Hardware,
                inputs.BuildWatch(new CameraHeat(HeatLimits.Highest, inputs.Time)), inputs.Journal, inputs.Time))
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

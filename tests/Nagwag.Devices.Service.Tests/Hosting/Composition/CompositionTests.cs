using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Composition;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Health.Reporting;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;

namespace Nagwag.Devices.Service.Tests.Hosting.Composition;

/// <summary>
/// How the camera is put together: which parts it runs as pretend, read the way an agent reads them, at
/// nagwag://health over MCP, and told once as the service starts; and which presence driver its setting picks, the
/// pretend one by default or the real one. A word or a key the settings don't know, or a blank word, is refused.
/// </summary>
[NonParallelizable]
public class CompositionTests
{
    /// <summary>How long a start, a connection or a read may take before the test gives up on it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>The setting that composes the camera with its real presence driver.</summary>
    private const string RealPresenceArgument = "--Composition:Presence=Real";

    /// <summary>The environment variable a shell sets the presence driver with.</summary>
    private const string PresenceVariable = "Composition__Presence";

    /// <summary>The variable the bench runner reads its board's mark from.</summary>
    private const string MarkVariable = "Composition__BenchBoard";

    /// <summary>A made-up number in the shape of a Pi's serial number.</summary>
    private const string MadeUpMark = "00000000c0ffee42";

    /// <summary>Where the wiring's own defaults put the two lines.</summary>
    private static readonly PresenceWiringOptions Wiring = new();

    /// <summary>The camera's composition's pretend parts, by their wire names in the enum's order.</summary>
    private static readonly string[] EightPretendParts =
    [
        "camera_module", "head_position", "radar", "heat_sensor", "thermal_sensor", "infrared_lights", "speaker",
        "board_link"
    ];

    /// <summary>The pretend parts under real presence: all of the eight but the radar and the heat sensor.</summary>
    private static readonly string[] SixPretendParts =
        ["camera_module", "head_position", "thermal_sensor", "infrared_lights", "speaker", "board_link"];

    /// <summary>With no presence setting at all, the composition chooses the pretend driver.</summary>
    [Test]
    public void NoSetting_ChoosesThePretendDriver()
    {
        var none = new ConfigurationBuilder().Build();

        var composition = CompositionOptions.From(none);

        Assert.That(composition.Presence, Is.EqualTo(DriverSource.Pretend));
    }

    /// <summary>A setting naming the pretend driver by either spelling gives the camera its pretend twin.</summary>
    [TestCase("Pretend")]
    [TestCase("pretend")]
    public async Task PretendByEitherSpelling_FitsThePretendPresenceSensor(string source)
    {
        string[] args = [$"--Composition:Presence={source}"];
        await using var service = Built(
            CameraComposition.Compose(CompleteCamera.Arguments(args), new PretendEventFlow()), out _);

        var presence = service.Services.GetRequiredService<IPresenceSensor>();

        Assert.That(presence, Is.InstanceOf<PretendPresenceSensor>());
    }

    /// <summary>
    /// Under real presence the camera's presence is the real driver, and its health names six parts pretend, the
    /// radar and the heat sensor no longer among them.
    /// </summary>
    [Test]
    public async Task RealPresence_FitsTheRealDriver_WithSixPartsPretend()
    {
        await using var service = Built(RealPresence(new PretendSensorLines(), new PretendRadarPort()), out var server);
        string?[]? pretend = null;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);
            pretend = await PretendPartsAsync(client);
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(service.Services.GetRequiredService<IPresenceSensor>(), Is.InstanceOf<PresenceSensorDriver>());
            Assert.That(pretend, Is.EqualTo(SixPretendParts));
        });
    }

    /// <summary>
    /// The real driver keeps to its settings: told to say every ten seconds that a wire couldn't be read, it says so
    /// again after ten, where by its own limits it would wait a minute.
    /// </summary>
    [Test]
    public async Task RealPresence_KeepsToItsSettings()
    {
        var clock = new FakeTimeProvider();
        var logs = new RecordingLogs();
        var lines = new PretendSensorLines();
        var builder = RealPresence(lines, new PretendRadarPort(), "--PresenceSensors:UnreadableNoteGap=00:00:10")
            .WithWebHost(web => web.ConfigureServices(services =>
                services.AddSingleton<TimeProvider>(clock).AddSingleton<ILoggerProvider>(logs)));
        await using var service = Built(builder, out _);
        var heatLine = lines.Line(Wiring.HeatSensorPin);
        await ((PresenceSensorDriver)service.Services.GetRequiredService<IPresenceSensor>())
            .QualifyAsync(CancellationToken.None);

        await StumbleAsync();
        await ControllerRig.UntilAsync(() => CountStumblesSaid() == 1, "The first line about the wire");
        clock.Advance(TimeSpan.FromSeconds(10));
        await StumbleAsync();

        await ControllerRig.UntilAsync(() => CountStumblesSaid() == 2, "The second line, ten seconds on,");
        return;

        // One look at the wire fails, and the next is good again.
        async Task StumbleAsync()
        {
            heatLine.FailReads();
            await LookAsync();
            heatLine.Set(high: false);
            await LookAsync();
        }

        async Task LookAsync()
        {
            var before = heatLine.Reads;
            await ControllerRig.UntilAsync(() =>
            {
                clock.Advance(PresenceLimits.Provisional.LinesPeriod);
                return heatLine.Reads > before;
            }, "The next look at the wire");
        }

        int CountStumblesSaid() => logs.Entries.Count(entry =>
            entry.Text.StartsWith("The heat sensor's line couldn't be read", StringComparison.Ordinal));
    }

    /// <summary>
    /// Real presence over the board's own lines and serial port is made and let go without a start, on a machine
    /// with neither, since nothing it is made with opens a pin or the port until the start qualifies the driver.
    /// </summary>
    [Test]
    public async Task RealPresence_OverTheBoardsOwnLinesAndPort_IsMadeAndLetGo_WithoutAStart()
    {
        var service = CameraComposition.Compose(CompleteCamera.Arguments([RealPresenceArgument]),
                new PretendEventFlow())
            .WithWebHost(web => web.UseTestServer())
            .Build();
        var presence = service.Services.GetRequiredService<IPresenceSensor>();

        Exception? thrown = null;
        try
        {
            await service.DisposeAsync();
        }
        catch (Exception failure)
        {
            thrown = failure;
        }

        Assert.Multiple(() =>
        {
            Assert.That(presence, Is.InstanceOf<PresenceSensorDriver>());
            Assert.That(thrown, Is.Null);
        });
    }

    /// <summary>
    /// A setting that names no driver source, a number among them, or a key the composition hasn't, stops the
    /// composition before anything is built, naming the key.
    /// </summary>
    [TestCase("--Composition:Camera=Garage", "Composition:Camera")]
    [TestCase("--Composition:Camera=1", "Composition:Camera")]
    [TestCase("--Composition:Camera=", "Composition:Camera")]
    [TestCase("--Composition:Camra=Real", "Camra")]
    [TestCase("--Composition:Presence=Garage", "Composition:Presence")]
    [TestCase("--Composition:Presence=1", "Composition:Presence")]
    [TestCase("--Composition:Presence=", "Composition:Presence")]
    [TestCase("--Composition:Presnce=Real", "Presnce")]
    public void AnUnknownWordOrKey_StopsTheComposition_NamingTheKey(string argument, string key)
    {
        var refusal = Assert.Throws<InvalidOperationException>(() =>
            CameraComposition.Compose(CompleteCamera.Arguments([argument]), new PretendEventFlow()));

        Assert.That(refusal?.Message, Does.Contain(key));
    }

    /// <summary>
    /// The bench runner's mark in the environment, as a settings file loaded for the Eye would leave it, stops the
    /// composition. The refusal names the key and never shows the number.
    /// </summary>
    [Test]
    public void TheBenchRunnersMark_StopsTheEye_NamingTheKey_NeverTheMark()
    {
        var left = Environment.GetEnvironmentVariable(MarkVariable);
        Environment.SetEnvironmentVariable(MarkVariable, MadeUpMark);
        try
        {
            var refusal = Assert.Throws<InvalidOperationException>(() =>
                CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow()));

            // Asked as a yes or no, so a failure never prints the number it found.
            var shown = refusal?.ToString().Contains(MadeUpMark, StringComparison.OrdinalIgnoreCase);
            Assert.Multiple(() =>
            {
                Assert.That(refusal?.Message, Does.Contain("BenchBoard"));
                Assert.That(shown, Is.False, "the refusal shows the mark's number");
            });
        }
        finally
        {
            Environment.SetEnvironmentVariable(MarkVariable, left);
        }
    }

    /// <summary>
    /// Real presence left in the process's environment, as a shell on the bench may leave it, never reaches a test's
    /// camera, which still runs on the pretend presence sensor.
    /// </summary>
    [Test]
    public async Task RealPresenceInTheEnvironment_LeavesATestsCameraOnThePretendSensor()
    {
        var left = Environment.GetEnvironmentVariable(PresenceVariable);
        Environment.SetEnvironmentVariable(PresenceVariable, "Real");
        try
        {
            await using var service = Built(
                CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow()), out _);

            Assert.That(service.Services.GetRequiredService<IPresenceSensor>(),
                Is.InstanceOf<PretendPresenceSensor>());
        }
        finally
        {
            Environment.SetEnvironmentVariable(PresenceVariable, left);
        }
    }

    /// <summary>
    /// Under real presence, lines whose reads fail and a radar that says nothing leave the radar and the heat sensor
    /// down and the device in Fault, and the presence it runs on is still the real driver, never its twin.
    /// </summary>
    [Test]
    public async Task RealPresence_OverLinesAndAPortThatFail_RunsInFault_NeverOnTheTwin()
    {
        var lines = new PretendSensorLines();
        lines.Line(Wiring.HeatSensorPin).FailReads();
        lines.Line(Wiring.RadarOutPin).FailReads();
        await using var service = Built(RealPresence(lines, new PretendRadarPort()), out _);
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        IReadOnlyList<PartHealth> presenceParts = [];

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Fault, "The device's Fault");
            presenceParts = PresencePartsIn(register);
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(service.Services.GetRequiredService<IPresenceSensor>(), Is.InstanceOf<PresenceSensorDriver>());
            Assert.That(presenceParts,
                Is.EquivalentTo(new[]
                {
                    new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse),
                    new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.NoResponse)
                }));
        });
    }

    /// <summary>
    /// Real sensors wake the camera on either one alone: with both healthy and the radar seeing nobody, the heat
    /// sensor alone takes the watching camera to detection. A sensor that dies quiet isn't found yet, so nothing may
    /// wait for both, and this test sets no wake rule of its own.
    /// </summary>
    [Test]
    public async Task RealPresence_ThePirAlone_WakesTheCamera()
    {
        var lines = new PretendSensorLines();
        var port = new PretendRadarPort();
        await using var service = Built(RealPresence(lines, port), out _);
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        var presence = service.Services.GetRequiredService<IPresenceSensor>();
        IReadOnlyList<PartHealth> beforeTheWave = [];

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            // The camera watches on the heat sensor first, then the radar is heard and the register sees both ok.
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");
            await using var radar = await HeardRadar.StartAsync(port, presence);
            await register.RefreshAsync(CancellationToken.None);
            beforeTheWave = PresencePartsIn(register);

            lines.Line(Wiring.HeatSensorPin).Set(true);
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Detection, "The camera's detection");
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(beforeTheWave,
                Is.EquivalentTo(new[] { PartHealth.Ok(DevicePart.Radar), PartHealth.Ok(DevicePart.HeatSensor) }));
        });
    }

    /// <summary>
    /// The camera composed as its program composes it names every part it runs as pretend, in the enum's order, and
    /// never the frame store, which is the service's own.
    /// </summary>
    [Test]
    public async Task TheCamerasComposition_NamesItsEightPretendParts_NeverTheFrameStore()
    {
        await using var service = CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow())
            .WithWebHost(web => web.UseTestServer())
            .Build();
        var server = InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        await service.StartAsync().WaitAsync(Patience);
        await using var client = await InMemoryDeviceHost.ConnectAsync(server).WaitAsync(Patience);

        var pretend = await PretendPartsAsync(client);

        Assert.Multiple(() =>
        {
            Assert.That(pretend, Is.EqualTo(EightPretendParts));
            Assert.That(pretend ?? [], Does.Not.Contain("frame_store"));
        });
    }

    /// <summary>A device put together by hand, with no composition given, names no pretend part.</summary>
    [Test]
    public async Task ABuilderGivenNoComposition_NamesNoPretendPart()
    {
        await using var device = await InMemoryDeviceHost.StartAsync(new PretendCamera()).WaitAsync(Patience);

        var pretend = await PretendPartsAsync(device.Client);

        Assert.That(pretend, Is.EqualTo(Array.Empty<string>()));
    }

    /// <summary>
    /// As it starts, the camera composed as its program composes it tells whoever runs it, once, which parts are
    /// pretend, by their wire names.
    /// </summary>
    [Test]
    public async Task TheCamerasComposition_SaysAsItStarts_WhichPartsArePretend()
    {
        var builder = CameraComposition.Compose(CompleteCamera.Arguments([]), new PretendEventFlow());

        var lines = await StartLinesAsync(builder);

        var named = string.Join(", ", EightPretendParts);
        Assert.That(lines,
            Is.EqualTo((string[])[$"Information: The device service is starting with these parts pretend: {named}."]));
    }

    /// <summary>A composition that runs no part as pretend says so as it starts.</summary>
    [Test]
    public async Task AnEmptyComposition_SaysAsItStarts_ThatNoPartIsPretend()
    {
        var builder = CompleteCamera.Create(new PretendCamera()).WithComposition(new FittedComposition([]));

        var lines = await StartLinesAsync(builder);

        Assert.That(lines,
            Is.EqualTo((string[])["Information: The device service is starting with no part pretend."]));
    }

    /// <summary>A device put together by hand, with no composition given, says nothing of pretend parts.</summary>
    [Test]
    public async Task ABuilderGivenNoComposition_SaysNothingOfPretendParts()
    {
        var lines = await StartLinesAsync(CompleteCamera.Create(new PretendCamera()));

        Assert.That(lines, Is.Empty);
    }

    /// <summary>
    /// Builds and starts the service, every line it logs kept, and answers what the host itself logged, each with its
    /// level.
    /// </summary>
    private static async Task<string[]> StartLinesAsync(DeviceHostBuilder builder)
    {
        using var logs = new RecordingLogs();
        await using var service = builder
            .WithWebHost(web => web.UseTestServer()
                .ConfigureServices(services => services.AddSingleton<ILoggerProvider>(logs)))
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);

        await service.StartAsync().WaitAsync(Patience);

        return
        [
            .. logs.Entries.Where(entry => entry.Category == typeof(DeviceHost).FullName)
                .Select(entry => $"{entry.Level}: {entry.Text}")
        ];
    }

    /// <summary>
    /// The camera composed with real presence and these arguments, over these pretend lines and port in place of the
    /// board's, so no test starts it over real pins or a real serial port.
    /// </summary>
    internal static DeviceHostBuilder RealPresence(
        PretendSensorLines lines, PretendRadarPort port, params string[] args) =>
        CameraComposition.Compose(CompleteCamera.Arguments([RealPresenceArgument, .. args]), new PretendEventFlow())
            .WithPresenceLines(_ => lines)
            .WithRadarPort(_ => port);

    /// <summary>
    /// The service this builder makes beside a pretend Pi, served in memory on the loopback addresses, and its server.
    /// </summary>
    internal static DeviceHost Built(DeviceHostBuilder builder, out TestServer server) =>
        BuiltOnThisComputer(CompleteCamera.BesideAPretendPi(builder), out server);

    /// <summary>The same with nothing pretend added, so it reads this computer's own files.</summary>
    internal static DeviceHost BuiltOnThisComputer(DeviceHostBuilder builder, out TestServer server)
    {
        var service = builder.WithWebHost(web => web.UseTestServer()).Build();
        server = InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        return service;
    }

    /// <summary>The radar's and the heat sensor's health as the register holds it now.</summary>
    private static IReadOnlyList<PartHealth> PresencePartsIn(HealthRegister register) =>
        [.. register.Parts.Where(health => IPresenceSensor.Parts.Contains(health.Part))];

    /// <summary>Reads the device's health over MCP, and the pretend parts it names.</summary>
    internal static async Task<string?[]?> PretendPartsAsync(McpClient client)
    {
        var read = await client.ReadResourceAsync(HealthResource.Address).AsTask().WaitAsync(Patience);
        var health = (TextResourceContents)read.Contents.Single();
        return HealthResourceTests.PretendPartsIn(JsonElement.Parse(health.Text));
    }
}

using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Guards;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Wiring;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Events;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting;

/// <summary>
/// The builder makes a real presence driver in the service's container: over the lines and serial port the wiring
/// names, the lines made before the driver and let go after it, a sensor given as it is never let go by the service,
/// and lines that fail with a radar that says nothing leave both parts down and the device in Fault. The real driver,
/// made or given as it is, beside any flow but the pretend one, is refused when it is built.
/// </summary>
public sealed class RealPresenceTests
{
    /// <summary>How long a test waits, in real time, for the service to start, stop or reach a state.</summary>
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    /// <summary>Where the wiring's own defaults put the two lines.</summary>
    private static readonly PresenceWiringOptions Wiring = new();

    /// <summary>The real driver's parts, as a refusal names them.</summary>
    private static readonly RealPartsWithoutPretendFlowHoles RealPresence = new("radar, heat_sensor");

    /// <summary>The words the build refuses the real driver with, beside any flow but the pretend one.</summary>
    private static readonly string RealPresenceRefusal =
        MessageText.Format(DeviceServiceStartMessage.RealPartsWithoutPretendFlow, RealPresence);

    private PretendSensorLines _lines = null!;
    private PretendRadarPort _port = null!;
    private List<string> _made = null!;
    private List<string> _portNames = null!;
    private TimeSpan _linesWait;

    /// <summary>Fresh lines, port and records for each test.</summary>
    [SetUp]
    public void SetUp()
    {
        _lines = new PretendSensorLines();
        _port = new PretendRadarPort();
        _made = [];
        _portNames = [];
    }

    /// <summary>The test's lines go with it, once its asserts have read them.</summary>
    [TearDown]
    public void TearDown() => _lines.Dispose();

    /// <summary>Asking for the presence sensor makes the lines first, and the driver over them after.</summary>
    [Test]
    public async Task ResolvingTheSensor_MakesTheLinesFirst()
    {
        await using var service = Build(Fitted(RealDriver));

        service.Services.GetRequiredService<IPresenceSensor>();

        Assert.That(_made, Is.EqualTo(new[] { "lines", "driver" }));
    }

    /// <summary>The pins and the port the wiring settings name are the ones taken and opened.</summary>
    [Test]
    public async Task ThePinsAndPortTheSettingsName_AreTheOnesUsed()
    {
        await using var service = Build(Fitted(RealDriver, "--PresenceWiring:HeatSensorPin=5",
            "--PresenceWiring:RadarOutPin=6", "--PresenceWiring:RadarPortName=/dev/test"));

        service.Services.GetRequiredService<IPresenceSensor>();

        Assert.Multiple(() =>
        {
            Assert.That(_lines.Taken, Is.EqualTo(new[] { 5, 6 }));
            Assert.That(_portNames, Is.EqualTo(new[] { "/dev/test" }));
        });
    }

    /// <summary>The wait set for letting the pins go is the one the lines are made with.</summary>
    [Test]
    public async Task ALongerPinRelease_IsWhatTheLinesAreMadeWith()
    {
        await using var service = Build(Fitted(RealDriver, "--Retries:LongestPinRelease=00:00:04"));

        service.Services.GetRequiredService<IPresenceSensor>();

        Assert.That(_linesWait, Is.EqualTo(TimeSpan.FromSeconds(4)));
    }

    /// <summary>
    /// A run's stop closes the radar's link and leaves the lines held; disposing the service lets the lines go, once,
    /// with no read after.
    /// </summary>
    [Test]
    public async Task ARun_ClosesTheLink_AndLetsTheLinesGoOnlyAfterTheDriver()
    {
        Exception? thrown;
        int disposalsAfterTheRun;
        await using (var service = Build(Fitted(RealDriver)))
        {
            thrown = await RunThenStopAsync(service,
                () => WithinAsync(_port.OpenedAsync(1), "The radar's first link"));
            disposalsAfterTheRun = _lines.Disposals;
        }

        var link = await _port.OpenedAsync(1);
        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(link.IsDisposed, Is.True);
            Assert.That(disposalsAfterTheRun, Is.Zero);
            Assert.That(_lines.Disposals, Is.EqualTo(1));
            Assert.That(_lines.ReadsAfterDisposal, Is.Zero);
        });
    }

    /// <summary>A presence sensor given as it is, though it can be let go, is never let go by the service.</summary>
    [Test]
    public async Task ADisposablePresenceInstance_IsNeverDisposedByTheService()
    {
        var presence = new CountedPresence();

        Exception? thrown;
        await using (var service = Build(Given(presence)))
            thrown = await RunThenStopAsync(service);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(presence.Disposals, Is.Zero);
        });
    }

    /// <summary>A driver the builder's factory made is let go by the container, once, when the service goes.</summary>
    [Test]
    public async Task ADriverTheFactoryMade_IsDisposedByTheContainer()
    {
        CountedPresence? made = null;

        await using (var service = Build(Fitted(_ => made = new CountedPresence())))
            service.Services.GetRequiredService<IPresenceSensor>();

        Assert.That(made?.Disposals, Is.EqualTo(1));
    }

    /// <summary>A service given a presence sensor as it is never makes the lines, from its start to its end.</summary>
    [Test]
    public async Task AServiceGivenAnInstance_NeverMakesTheLines()
    {
        Exception? thrown;
        await using (var service = Build(Given(new PretendPresenceSensor())))
            thrown = await RunThenStopAsync(service);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(_made, Is.Empty);
        });
    }

    /// <summary>
    /// Lines whose reads fail and a radar that sends nothing leave the radar and the heat sensor down, not answering,
    /// and the device in Fault, and the start still goes on.
    /// </summary>
    [Test]
    public async Task FailingLinesAndASilentPort_LeaveBothPartsDown_AndTheDeviceInFault()
    {
        _lines.Line(Wiring.HeatSensorPin).FailReads();
        _lines.Line(Wiring.RadarOutPin).FailReads();
        await using var service = Build(Fitted(RealDriver));
        var states = service.Services.GetRequiredService<CameraStates>();
        var register = service.Services.GetRequiredService<HealthRegister>();
        IReadOnlyList<PartHealth> presenceParts = [];

        var thrown = await RunThenStopAsync(service, async () =>
        {
            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Fault, "The device's Fault");
            presenceParts = [.. register.Parts.Where(health => IPresenceSensor.Parts.Contains(health.Part))];
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(presenceParts,
                Is.EquivalentTo(new[]
                {
                    new PartHealth(DevicePart.Radar, PartCondition.Unavailable, PartReason.NoResponse),
                    new PartHealth(DevicePart.HeatSensor, PartCondition.Unavailable, PartReason.NoResponse)
                }));
        });
    }

    /// <summary>
    /// The real driver given to the builder to make, with no composition, beside a flow that isn't the pretend one,
    /// stops the build.
    /// </summary>
    [Test]
    public void TheRealDriver_GivenBesideAnotherFlow_StopsTheBuild()
    {
        var builder = Swapped(OnAnotherFlow().WithPresenceSensor(RealDriver));

        var refusal = Assert.Throws<InvalidOperationException>(() => Build(builder));

        Assert.That(refusal?.Message, Is.EqualTo(RealPresenceRefusal));
    }

    /// <summary>
    /// The real driver given as it is, with no composition, beside a flow that isn't the pretend one, stops the build.
    /// </summary>
    [Test]
    public async Task TheRealDriverInstance_GivenBesideAnotherFlow_StopsTheBuild()
    {
        await using var driver = new PresenceSensorDriver(_lines.TakeLine(Wiring.HeatSensorPin),
            _lines.TakeLine(Wiring.RadarOutPin), _port, PresenceLimits.Provisional,
            new PresenceLog(NullLogger<PresenceLog>.Instance), TimeProvider.System);
        var builder = Swapped(OnAnotherFlow().WithPresenceSensor(driver));

        var refusal = Assert.Throws<InvalidOperationException>(() => Build(builder));

        Assert.That(refusal?.Message, Is.EqualTo(RealPresenceRefusal));
    }

    /// <summary>The real driver over the inputs the builder made, recorded as it is made.</summary>
    private PresenceSensorDriver RealDriver(PresenceInputs inputs)
    {
        _made.Add("driver");
        return new PresenceSensorDriver(inputs.HeatSensorLine, inputs.RadarOutLine, inputs.RadarPort,
            inputs.Limits, inputs.Journal, inputs.Time);
    }

    /// <summary>
    /// A complete camera whose presence sensor the builder makes with this, over the test's own lines and port, each
    /// recorded as it is made or named.
    /// </summary>
    private DeviceHostBuilder Fitted<TPresence>(Func<PresenceInputs, TPresence> make, params string[] args)
        where TPresence : IPresenceSensor, IQualifies, IStops =>
        Swapped(CompleteCamera.Create(new PretendCamera(), args).WithPresenceSensor(make));

    /// <summary>A complete camera given this presence sensor as it is, the test's lines and port beside it.</summary>
    private DeviceHostBuilder Given(IPresenceSensor presence) =>
        Swapped(CompleteCamera.Create(new PretendCamera()).WithPresenceSensor(presence));

    /// <summary>A complete camera, on a flow that isn't the pretend one, given no composition.</summary>
    private static DeviceHostBuilder OnAnotherFlow() =>
        CompleteCamera.Create(new PretendCamera(), new PretendPresenceSensor(), new PretendThermalSensor(),
            new PretendSpeaker(), new FlowReaderTests.ScriptedFlow());

    /// <summary>The builder with the test's lines and port in place of the board's, each recorded when asked.</summary>
    private DeviceHostBuilder Swapped(DeviceHostBuilder builder) =>
        builder
            .WithPresenceLines(longestLettingGo =>
            {
                _made.Add("lines");
                _linesWait = longestLettingGo;
                return _lines;
            })
            .WithRadarPort(name =>
            {
                _portNames.Add(name);
                return _port;
            });

    /// <summary>The service this builder makes, served in memory on the loopback addresses.</summary>
    private static DeviceHost Build(DeviceHostBuilder builder)
    {
        var service = builder.WithWebHost(web => web.UseTestServer()).Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        return service;
    }

    /// <summary>
    /// Runs the service, waits until its start has qualified its drivers and opened its gate and this has happened,
    /// asks it to stop, and gives what the run threw, or nothing for a clean end.
    /// </summary>
    internal static async Task<Exception?> RunThenStopAsync(DeviceHost service, Func<Task>? meanwhile = null)
    {
        var started = service.Services.GetRequiredService<StartupSignal>().WaitUntilOpenAsync(CancellationToken.None);

        var running = service.RunAsync();
        await WithinAsync(started, "The service's start");
        if (meanwhile is not null)
            await meanwhile();
        service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        try
        {
            await WithinAsync(running, "The run's end");
            return null;
        }
        catch (Exception thrown) when (thrown is not AssertionException)
        {
            return thrown;
        }
    }

    /// <summary>Waits, in real time, for this to finish, and fails the test when it doesn't in time.</summary>
    private static async Task WithinAsync(Task task, string what)
    {
        if (await Task.WhenAny(task, Task.Delay(Wait)) != task)
            Assert.Fail($"{what} never came.");
        await task;
    }

    /// <summary>Waits, in real time, for this answer, and fails the test when it doesn't come in time.</summary>
    private static async Task<T> WithinAsync<T>(Task<T> task, string what)
    {
        await WithinAsync((Task)task, what);
        return await task;
    }
}

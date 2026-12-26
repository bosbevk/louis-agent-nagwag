using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Messages.Stop;
using Nagwag.Devices.Service.Tests.Gate.Failures;
using Nagwag.Devices.Service.Tests.Health.Fakes;
using Nagwag.Devices.Service.Tests.Hosting.Qualification;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping;

/// <summary>
/// The device's stop ends every driver with work of its own, once, after the lights, whether or not it proved itself
/// at the start; a stop that hangs is walked away from at the deadline and one that throws holds up nothing after it.
/// </summary>
public sealed class DriverStopTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private FakeTimeProvider _time = null!;
    private FrameStore _frames = null!;
    private RecordingLogger<OrderlyStop> _log = null!;
    private RecordingLogs _logs = null!;

    /// <summary>A fresh clock and logs for each test.</summary>
    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _frames = new FrameStore(FrameLimits.Default, _time);
        _log = new RecordingLogger<OrderlyStop>();
        _logs = new RecordingLogs();
    }

    /// <summary>The frame store's timer goes with it, and the logs.</summary>
    [TearDown]
    public void TearDown()
    {
        _frames.Dispose();
        _logs.Dispose();
    }

    /// <summary>The service's stop ends the fitted presence sensor's own work once, and the run ends clean.</summary>
    [Test]
    public async Task AFittedDriverWithWorkOfItsOwn_IsStoppedOnce()
    {
        var sensor = new StoppingSensor();
        await using var service = Build(sensor);

        var thrown = await RunThenStopAsync(service);

        Assert.Multiple(() =>
        {
            Assert.That(sensor.Stops, Is.EqualTo(1));
            Assert.That(thrown, Is.Null);
        });
    }

    /// <summary>A driver is stopped even when the start walked away before anything qualified.</summary>
    [Test]
    public async Task ADriver_IsStopped_ThoughTheStartNeverQualified()
    {
        var sensor = new StoppingSensor();
        var stop = await StopAfterQualifyingAsync(new HeldLights(), sensor, walkAway: true);

        var stopping = stop.RunAsync();
        _time.Advance(Deadline);
        await stopping.WaitAsync(Wait);

        Assert.That(sensor.Stops, Is.EqualTo(1));
    }

    /// <summary>
    /// A driver that must prove itself is stopped even when its own qualification hung past the deadline and the start
    /// walked away from it, since that attempt may still have left its work running.
    /// </summary>
    [Test]
    public async Task ADriverWhoseQualificationWasWalkedAwayFrom_IsStopped()
    {
        var sensor = new HeldSensor();
        var stop = await StopAfterQualifyingAsync(new HeldLights(), sensor, walkAway: true);

        var stopping = stop.RunAsync();
        _time.Advance(Deadline);
        await stopping.WaitAsync(Wait);

        Assert.That(sensor.Stops, Is.EqualTo(1));
    }

    /// <summary>
    /// A driver's stop that hangs is walked away from at the stop's deadline, logged naming its parts, and the run
    /// ends with the stop's failure.
    /// </summary>
    [Test]
    public async Task AHungDriverStop_IsWalkedAwayFrom_AndFailsTheRun()
    {
        var sensor = new StoppingSensor { StopHangs = true };
        await using var service = Build(sensor, "--OrderlyStop:Deadline=00:00:00.200");

        var thrown = await RunThenStopAsync(service);
        var lines = StopLines();

        Assert.Multiple(() =>
        {
            Assert.That(sensor.Stops, Is.EqualTo(1));
            Assert.That(thrown, Is.InstanceOf<OrderlyStopFailedException>());
            Assert.That(lines, Has.Count.EqualTo(1));
            Assert.That(lines.Select(line => line.Level), Is.EqualTo(new[] { LogLevel.Warning }));
            Assert.That(lines.Select(line => line.Text), Has.One.Contains("radar, heat_sensor"));
        });
    }

    /// <summary>
    /// A driver's stop that throws is logged naming its parts and handed back, and the wait for the abandoned
    /// attempts still runs after it.
    /// </summary>
    [Test]
    public async Task AThrowingDriverStop_IsLogged_AndTheAbandonedWaitStillRuns()
    {
        var sensor = new StoppingSensor { StopFailure = new IOException("the link's own close") };
        var stop = await StopAfterQualifyingAsync(new HeldLights(), sensor, walkAway: true);

        var stopping = stop.RunAsync();
        _time.Advance(Deadline);
        var failures = await stopping.WaitAsync(Wait);
        var texts = _log.Lines.Select(line => line.Text).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(failures, Has.Count.EqualTo(2));
            Assert.That(texts, Has.Count.EqualTo(2));
            Assert.That(texts.FirstOrDefault(), Does.Contain("radar, heat_sensor").And.Contain("the link's own close"));
            Assert.That(texts.LastOrDefault(), Is.EqualTo(MessageText.Template(StopMessage.AbandonedNeverCompleted)));
        });
    }

    /// <summary>The drivers are stopped only once the lights are held dark and stopped.</summary>
    [Test]
    public async Task TheDrivers_AreStopped_AfterTheLightsInhibitAndStop()
    {
        var lights = new HeldLights(held: false);
        IReadOnlyList<string> askedOfTheLights = [];
        var sensor = new StoppingSensor { AtStop = () => askedOfTheLights = lights.Asked };
        var stop = await StopAfterQualifyingAsync(lights, sensor);

        var failures = await stop.RunAsync().WaitAsync(Wait);

        Assert.Multiple(() =>
        {
            Assert.That(sensor.Stops, Is.EqualTo(1));
            Assert.That(askedOfTheLights, Is.EqualTo(new[] { "qualify", "qualified", "inhibit", "stop" }));
            Assert.That(failures, Is.Empty);
        });
    }

    /// <summary>The pretend presence sensor has no work of its own, so the service's stop leaves it clean.</summary>
    [Test]
    public async Task ThePretendPresenceSensor_LeavesTheStopClean()
    {
        await using var service = Build(new PretendPresenceSensor());

        var thrown = await RunThenStopAsync(service);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(StopLines(), Is.Empty);
        });
    }

    /// <summary>
    /// A complete camera with this presence sensor and these arguments, its logs kept, served in memory.
    /// </summary>
    private DeviceHost Build(IPresenceSensor presence, params string[] args)
    {
        var service = CompleteCamera.Create(new PretendCamera(), presence, new PretendThermalSensor(),
                new PretendSpeaker(), new PretendEventFlow(), args)
            .WithWebHost(web => web.UseTestServer()
                .ConfigureServices(services => services.AddSingleton<ILoggerProvider>(_logs)))
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        return service;
    }

    /// <summary>
    /// Runs the service, asks it to stop once it has started, and gives what the run threw, or nothing for a clean
    /// end.
    /// </summary>
    private static async Task<Exception?> RunThenStopAsync(DeviceHost service)
    {
        var lifetime = service.Services.GetRequiredService<IHostApplicationLifetime>();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lifetime.ApplicationStarted.Register(() => started.TrySetResult());

        var running = service.RunAsync();
        await started.Task.WaitAsync(Wait);
        lifetime.StopApplication();
        try
        {
            await running.WaitAsync(Wait);
            return null;
        }
        catch (Exception thrown)
        {
            return thrown;
        }
    }

    /// <summary>What the device's own stop logged in the service.</summary>
    private List<LogEntry> StopLines() =>
        [.. _logs.Entries.Where(entry => entry.Category == typeof(OrderlyStop).FullName)];

    /// <summary>
    /// The stop of a camera with these lights and this sensor, once its start has qualified the lights, and the sensor
    /// when it must prove itself, or, walking away, once the start has walked away from them at its deadline.
    /// </summary>
    private async Task<OrderlyStop> StopAfterQualifyingAsync<TSensor>(
        HeldLights lights, TSensor sensor, bool walkAway = false)
        where TSensor : IPresenceSensor, IStops
    {
        List<QualifyingDriver> qualifying = [new(lights, [DevicePart.InfraredLights])];
        List<Task> began = [lights.QualificationBegan];
        if (sensor is HeldSensor held)
        {
            qualifying.Add(new QualifyingDriver(held, IPresenceSensor.Parts));
            began.Add(held.QualificationBegan);
        }

        HealthRegister.Source[] sources =
        [
            new(new PretendCamera(), [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_frames, [DevicePart.FrameStore]),
            new(sensor, IPresenceSensor.Parts),
            new(new PretendSpeaker(), [DevicePart.Speaker]),
            new(lights, [DevicePart.InfraredLights])
        ];
        var register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
        var overdue = new OverdueCalls(_time, NullLogger<OverdueCalls>.Instance);
        var calls = new PartCalls(register, overdue, camera: null);
        var qualification = new StartupQualification(qualifying, calls, register,
            Options.Create(new QualificationOptions { Deadline = Deadline }), _time,
            NullLogger<StartupQualification>.Instance);
        // Each attempt begins on a thread of its own, so the clock moves only once every driver was asked to qualify.
        var start = qualification.RunAsync(CancellationToken.None);
        if (walkAway)
        {
            await Task.WhenAll(began).WaitAsync(Wait);
            _time.Advance(Deadline);
        }

        await start.WaitAsync(Wait);

        var options = Options.Create(new OrderlyStopOptions { Deadline = Deadline });
        StoppingDriver[] drivers = [new(sensor, IPresenceSensor.Parts)];
        return new OrderlyStop(new LightsInhibit(lights, calls), lights, drivers, qualification, calls, register,
            options, _time, _log);
    }
}

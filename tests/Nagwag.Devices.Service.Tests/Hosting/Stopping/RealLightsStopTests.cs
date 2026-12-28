using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Events;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.History;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Lights;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Lights;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Storage.Testing;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping;

/// <summary>
/// The service's stop over the real lights' driver and the pretend lights' hardware, with a history in a fake folder:
/// lit lights are left dark, whether the controller failed, the inhibit did or the inhibit never came back, with their
/// clean off saved, so a restart qualifies them. A stop during a held qualification saves nothing, nor lights them when
/// it finishes late, and lights whose qualification broke halfway are held dark long before it.
/// </summary>
[NonParallelizable]
public sealed class RealLightsStopTests
{
    private string _folder = null!;
    private FolderPlatform _platform = null!;
    private PretendLightsHardware _hardware = null!;

    // The clock the lights' driver runs on, or none for the device's own.
    private TimeProvider? _lightsClock;

    /// <summary>A folder with an installed history, and fresh pretend lights.</summary>
    [SetUp]
    public async Task InstallAsync()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-real-lights-").FullName;
        _platform = new FolderPlatform();
        _hardware = new PretendLightsHardware();
        _lightsClock = null;
        await CameraCompositionTests.InstallAsync(_folder, _platform);
    }

    /// <summary>The folder goes, with the platform.</summary>
    [TearDown]
    public void RemoveTheFolder()
    {
        _platform.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// A controller that fails with the lights on fails the run with its own failure, and leaves them dark, their
    /// clean off saved, so a restart qualifies them.
    /// </summary>
    [Test]
    public async Task AControllerThatFails_WithTheLightsOn_SavesTheirCleanOff()
    {
        var failure = new InvalidOperationException("the board's own bug");
        var flow = new CuedFailureFlow(failure);
        var rig = Build(_hardware, flow);
        await using var service = rig.Service;

        var running = service.RunAsync();
        await rig.LitAsync();
        flow.Fail();
        var thrown = await CaughtAsync(running.WaitAsync(TimeSpan.FromSeconds(10)));

        Assert.Multiple(async () =>
        {
            Assert.That(thrown, Is.SameAs(failure));
            Assert.That(_hardware.IsLit, Is.False);
            Assert.That(await RestartedHealthAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>
    /// A clean stop whose inhibit throws still switches the lit lights off and saves the clean off, and the run fails
    /// with the stop's failure.
    /// </summary>
    [Test]
    public async Task ACleanStop_WithAFailedInhibit_StillSavesTheCleanOff()
    {
        var rig = Build(new InhibitFailsPort(_hardware), new CuedFailureFlow(new InvalidOperationException()));
        await using var service = rig.Service;

        var running = service.RunAsync();
        await rig.LitAsync();
        service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        var thrown = await CaughtAsync(running.WaitAsync(TimeSpan.FromSeconds(10)));

        Assert.Multiple(async () =>
        {
            Assert.That(thrown, Is.InstanceOf<OrderlyStopFailedException>());
            Assert.That(_hardware.IsLit, Is.False);
            Assert.That(await RestartedHealthAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.InfraredLights)));
        });
    }

    /// <summary>
    /// A clean stop whose inhibit never comes back is only delayed by it: the lit lights are switched off by their own
    /// stop, and the run fails with the inhibit's failure.
    /// </summary>
    [Test]
    public async Task ACleanStop_WithAnInhibitThatNeverComesBack_StillDarkensTheLights()
    {
        var letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var rig = Build(new InhibitHangsPort(_hardware, letGo.Task),
            new CuedFailureFlow(new InvalidOperationException()));
        await using var service = rig.Service;
        try
        {
            // The run has a thread of its own, or an inhibit that blocks its caller would block the test.
            var running = Task.Run(() => service.RunAsync());
            await rig.LitAsync();
            service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
            var thrown = await CaughtAsync(running.WaitAsync(TimeSpan.FromSeconds(10)));

            Assert.Multiple(() =>
            {
                Assert.That(thrown, Is.InstanceOf<OrderlyStopFailedException>());
                Assert.That(thrown?.InnerException?.Message,
                    Does.StartWith("the lights didn't answer within 00:00:02"));
                Assert.That(_hardware.IsLit, Is.False);
            });
        }
        finally
        {
            letGo.SetResult();
        }
    }

    /// <summary>
    /// A stop during a held qualification saves nothing, the folder byte for byte as found, and the qualification,
    /// finishing after the stop's inhibit, never lights the lights, which refuse an on.
    /// </summary>
    [Test]
    public async Task AStopDuringAHeldQualification_SavesNothing_AndALateFinishNeverLights()
    {
        var found = FolderBytes();
        var held = _hardware.Hold(LightsCall.Read);
        var rig = Build(_hardware, new CuedFailureFlow(new InvalidOperationException()),
            "--OrderlyStop:Deadline=00:00:00.200");
        await using var service = rig.Service;

        var starting = service.StartAsync();
        await held.Reached.WaitAsync(TimeSpan.FromSeconds(10));
        service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        var failed = await CaughtAsync(starting.WaitAsync(TimeSpan.FromSeconds(10)));
        var saved = FolderBytes();
        held.Release();
        var on = await CaughtAsync(rig.Driver!.TurnOnAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)));

        Assert.Multiple(() =>
        {
            Assert.That(failed, Is.Not.Null);
            Assert.That(saved, Is.EqualTo(found));
            Assert.That(on, Is.InstanceOf<PartFailedException>());
            Assert.That(_hardware.IsLit, Is.False);
            Assert.That(_hardware.IsInhibited, Is.True);
        });
    }

    /// <summary>
    /// Lights whose qualification breaks as their own watch begins have nothing that guards them, so the start holds
    /// them dark: an output that sticks on after it gives no light, long before the stop. The device and the driver
    /// itself both say that they are down, and an on is refused.
    /// </summary>
    [Test]
    public async Task LightsThatBreakHalfwayTheirQualification_AreHeldDarkFromThenOn()
    {
        _lightsClock = new BeatlessClock();
        var rig = Build(_hardware, new CuedFailureFlow(new InvalidOperationException()));
        await using var service = rig.Service;
        var register = service.Services.GetRequiredService<HealthRegister>();

        // A run that ends before the rest of the device is ready tells its own failure.
        var running = service.RunAsync();
        await ControllerRig.UntilAsync(() => running.IsCompleted || register.Readiness == Readiness.Ready,
            "The rest of the device, ready");
        if (running.IsCompleted)
            await running;

        _hardware.StickOn();
        await register.RefreshAsync(CancellationToken.None);
        var said = (await rig.Driver!.CheckHealthAsync(CancellationToken.None)).Single();
        var need = register.Check(new CapabilityRule([DevicePart.InfraredLights]));
        var (litBefore, inhibitedBefore) = (_hardware.IsLit, _hardware.IsInhibited);
        var on = await CaughtAsync(rig.Driver.TurnOnAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)));
        service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        await running.WaitAsync(TimeSpan.FromSeconds(10));

        var held = new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.NoResponse);
        Assert.Multiple(() =>
        {
            Assert.That(said.Condition, Is.EqualTo(PartCondition.Unavailable), "the driver's own word");
            // The inhibit alone makes that word so, and a driver with nothing watching it mustn't lean on it.
            Assert.That(rig.Driver.IsQualified, Is.False);
            Assert.That(need.IsMet, Is.False);
            Assert.That(need.Failing, Is.EqualTo(new[] { held }));
            Assert.That((litBefore, inhibitedBefore), Is.EqualTo((false, true)), "stuck on, before the stop");
            Assert.That(on, Is.InstanceOf<PartFailedException>());
            Assert.That((_hardware.IsLit, _hardware.IsInhibited), Is.EqualTo((false, true)), "after the stop");
        });
    }

    /// <summary>The camera with the real lights' driver over this port, and this flow, its history in the
    /// folder.</summary>
    private Rig Build(ILightsHardware port, IEventFlow flow, params string[] args)
    {
        var rig = new Rig();
        rig.Service = CompleteCamera.Create(new PretendCamera(), new PretendPresenceSensor(),
                new PretendThermalSensor(), new PretendSpeaker(), flow,
                [$"--Lights:HistoryFolder={_folder}", .. args])
            .WithInfraredLights(inputs =>
                rig.Driver = new InfraredLightsDriver(port, inputs.History, inputs.Journal,
                    _lightsClock ?? inputs.Time))
            .WithHistoryWriter(_platform.CreateWriter)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        InMemoryDeviceHost.TellAddresses(rig.Service, InMemoryDeviceHost.LoopbackAddresses);
        return rig;
    }

    /// <summary>The lights' health as a new driver over the same folder finds it at its start.</summary>
    private async Task<PartHealth> RestartedHealthAsync()
    {
        var history = new HistoryLocation(_folder, _platform.CreateWriter);
        await using var restarted = new InfraredLightsDriver(new PretendLightsHardware(), history,
            new ProtectionLog(NullLogger<ProtectionLog>.Instance), TimeProvider.System);
        await restarted.QualifyAsync(CancellationToken.None);
        return (await restarted.CheckHealthAsync(CancellationToken.None)).Single();
    }

    /// <summary>Every file in the folder, by name, with its bytes.</summary>
    private Dictionary<string, byte[]> FolderBytes() =>
        Directory.EnumerateFiles(_folder).ToDictionary(file => Path.GetFileName(file), File.ReadAllBytes);

    /// <summary>What a call threw, or nothing when it finished.</summary>
    private static async Task<Exception?> CaughtAsync(Task call)
    {
        try
        {
            await call;
            return null;
        }
        catch (Exception thrown)
        {
            return thrown;
        }
    }

    /// <summary>The service built, and the lights' driver it made, once it made one.</summary>
    private sealed class Rig
    {
        /// <summary>The service.</summary>
        public DeviceHost Service { get; set; } = null!;

        /// <summary>The lights' driver, made by the service as it is built.</summary>
        public InfraredLightsDriver? Driver { get; set; }

        /// <summary>Turns the lights on through their driver once the started service has qualified them.</summary>
        public async Task LitAsync()
        {
            while (Driver is null || (await Driver.CheckHealthAsync(CancellationToken.None)).Single().Condition !=
                   PartCondition.Ok)
                await Task.Delay(5);
            await Driver.TurnOnAsync(CancellationToken.None);
        }
    }

    /// <summary>
    /// The real clock, but for a beat that comes again and again, which it can't make. The lights' driver asks for one
    /// last of all in its qualification, as its watchdog begins.
    /// </summary>
    private sealed class BeatlessClock : TimeProvider
    {
        /// <inheritdoc />
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
            period == Timeout.InfiniteTimeSpan
                ? base.CreateTimer(callback, state, dueTime, period)
                : throw new InvalidOperationException("nobody foresaw this");
    }

    /// <summary>
    /// The pretend lights behind a port whose inhibit throws without asserting, as a bus that didn't answer.
    /// </summary>
    private sealed class InhibitFailsPort(PretendLightsHardware hardware) : BrokenInhibitPort(hardware)
    {
        /// <summary>Throws, and asserts nothing.</summary>
        public override void AssertInhibit() => throw new IOException("the inhibit's own bus");
    }

    /// <summary>
    /// The pretend lights behind a port whose inhibit blocks its caller's thread and asserts nothing, as a call stuck
    /// in the kernel would, until the test lets it go.
    /// </summary>
    private sealed class InhibitHangsPort(PretendLightsHardware hardware, Task until) : BrokenInhibitPort(hardware)
    {
        /// <summary>Waits for the test, and asserts nothing.</summary>
        public override void AssertInhibit() => until.GetAwaiter().GetResult();
    }

    /// <summary>The pretend lights behind a port that works but for its inhibit.</summary>
    private abstract class BrokenInhibitPort(PretendLightsHardware hardware) : ILightsHardware
    {
        /// <inheritdoc />
        public LightsLimits Limits => hardware.Limits;

        /// <inheritdoc />
        public Task SwitchAsync(LightsOutput output, CancellationToken cancellationToken) =>
            hardware.SwitchAsync(output, cancellationToken);

        /// <inheritdoc />
        public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken) =>
            hardware.ReadOutputAsync(cancellationToken);

        /// <inheritdoc />
        public Task<LightsReading> ReadAsync(CancellationToken cancellationToken) =>
            hardware.ReadAsync(cancellationToken);

        /// <summary>Goes wrong in the way the test's port says.</summary>
        public abstract void AssertInhibit();
    }

    /// <summary>A board's flow that opens and waits, then fails its read when the test cues it.</summary>
    private sealed class CuedFailureFlow(Exception failure) : IEventFlow
    {
        private readonly TaskCompletionSource _cue = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Makes the read fail now.</summary>
        public void Fail() => _cue.TrySetResult();

        /// <summary>Opens at once.</summary>
        public Task OpenAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>Waits for the cue, or the reader's stop, and then throws the failure.</summary>
        public async IAsyncEnumerable<FlowInput> ReadAllAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await _cue.Task.WaitAsync(cancellationToken);
            throw failure;
#pragma warning disable CS0162 // An iterator needs a yield, though this one never reaches it.
            yield break;
#pragma warning restore CS0162
        }
    }
}

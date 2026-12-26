using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.State;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Control.Events;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Messages.Start;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification;

/// <summary>
/// The service's start with the lights fitted: they are qualified once the addresses are checked and before the gate
/// opens, a refused start asserts their inhibit first and qualifies nothing, and a deadline the clock can't keep stops
/// the start.
/// </summary>
[NonParallelizable]
public sealed class QualifiedStartTests
{
    /// <summary>A started service has qualified its lights.</summary>
    [Test]
    public async Task AStart_QualifiesTheLights()
    {
        var lights = new HeldLights(held: false);

        await using var service = await InMemoryDeviceHost.StartAsync(parts =>
            CompleteCamera.Give(parts, new PretendCamera()).WithInfraredLights(_ => lights));

        Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified" }));
    }

    /// <summary>
    /// Lights that hang at qualification and at every check are held as timed out at the deadline and never asked
    /// again, so the camera's Boot still reaches Watching, the lights unavailable for driver_timed_out.
    /// </summary>
    [Test]
    public async Task LightsThatHang_StillLetTheCameraWatch()
    {
        var lights = new HeldLights { CheckHangs = true };
        try
        {
            await using var service = await InMemoryDeviceHost.StartAsync(
                parts => CompleteCamera.Give(parts, new PretendCamera()).WithInfraredLights(_ => lights),
                "--Qualification:Deadline=00:00:00.200");
            var states = service.Server.Services.GetRequiredService<CameraStates>();

            await ControllerRig.UntilAsync(() => states.Current == OperatingState.Watching, "The camera's watch");
            var held = service.Server.Services.GetRequiredService<HealthRegister>().Parts
                .Single(health => health.Part == DevicePart.InfraredLights);

            Assert.That(held,
                Is.EqualTo(new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable,
                    PartReason.DriverTimedOut)));
        }
        finally
        {
            lights.Release();
        }
    }

    /// <summary>A start refused at the address check asserts the lights' inhibit and qualifies nothing.</summary>
    [Test]
    public async Task ARefusedStart_InhibitsTheLights_AndQualifiesNothing()
    {
        var lights = new HeldLights(held: false);
        await using var service = CompleteCamera.Create(new PretendCamera())
            .WithInfraredLights(_ => lights)
            .WithWebHost(web => web.UseTestServer())
            .Build();

        var refused = await CaughtAsync(service.StartAsync());

        Assert.Multiple(() =>
        {
            Assert.That(refused?.Message,
                Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoAddressToCheck)));
            Assert.That(lights.Asked, Is.EqualTo(new[] { "inhibit" }));
        });
    }

    /// <summary>
    /// A controller that fails still has the run inhibit and stop the lights, and the run still fails with the
    /// controller's own failure.
    /// </summary>
    [Test]
    public async Task AControllerThatFails_StillStopsTheLights()
    {
        var failure = new InvalidOperationException("the board's own bug");
        var flow = new FlowReaderTests.ScriptedFlow(onRead: failure);
        var lights = new HeldLights(held: false);
        await using var service = CompleteCamera.Create(new PretendCamera(), new PretendPresenceSensor(),
                new PretendThermalSensor(), new PretendSpeaker(), flow)
            .WithInfraredLights(_ => lights)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);

        var thrown = await CaughtAsync(service.RunAsync().WaitAsync(TimeSpan.FromSeconds(10)));

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.SameAs(failure));
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified", "inhibit", "stop" }));
        });
    }

    /// <summary>
    /// A controller that fails, with an inhibit that fails at the stop, fails the run with both, the controller's
    /// first, and the lights are still asked to stop.
    /// </summary>
    [Test]
    public async Task AControllerThatFails_WithAFailedInhibit_FailsTheRunWithBoth()
    {
        var failure = new InvalidOperationException("the board's own bug");
        var lights = new HeldLights(held: false) { InhibitFails = true };
        await using var service = CompleteCamera.Create(new PretendCamera(), new PretendPresenceSensor(),
                new PretendThermalSensor(), new PretendSpeaker(), new FlowReaderTests.ScriptedFlow(onRead: failure))
            .WithInfraredLights(_ => lights)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);

        var thrown = await CaughtAsync(service.RunAsync().WaitAsync(TimeSpan.FromSeconds(10)));

        var failures = (thrown as AggregateException)?.InnerExceptions;
        Assert.Multiple(() =>
        {
            Assert.That(failures?[0], Is.SameAs(failure));
            Assert.That(failures, Has.Count.EqualTo(2));
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified", "inhibit", "stop" }));
        });
    }

    /// <summary>
    /// A clean stop whose inhibit fails fails the run on its own, so whoever ran the program hears the lights weren't
    /// held dark.
    /// </summary>
    [Test]
    public async Task ACleanStop_WithAFailedInhibit_FailsTheRun()
    {
        var lights = new HeldLights(held: false) { InhibitFails = true };
        await using var service = CompleteCamera.Create(new PretendCamera(), new PretendPresenceSensor(),
                new PretendThermalSensor(), new PretendSpeaker(), new PretendEventFlow())
            .WithInfraredLights(_ => lights)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);

        var running = service.RunAsync();
        while (lights.Asked.Count < 2)
            await Task.Delay(1);
        service.Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        var thrown = await CaughtAsync(running.WaitAsync(TimeSpan.FromSeconds(10)));

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.InstanceOf<OrderlyStopFailedException>());
            Assert.That(thrown?.InnerException, Is.Not.Null);
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified", "inhibit", "stop" }));
        });
    }

    /// <summary>A refused start whose inhibit fails still throws its refusal, with the failure beneath it.</summary>
    [Test]
    public async Task ARefusedStart_WithAFailedInhibit_StillThrowsItsRefusal()
    {
        var lights = new HeldLights(held: false) { InhibitFails = true };
        await using var service = CompleteCamera.Create(new PretendCamera())
            .WithInfraredLights(_ => lights)
            .WithWebHost(web => web.UseTestServer())
            .Build();

        var refused = await CaughtAsync(service.StartAsync());

        Assert.Multiple(() =>
        {
            Assert.That(refused?.Message,
                Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoAddressToCheck)));
            Assert.That(refused?.InnerException, Is.Not.Null);
            Assert.That(lights.Asked, Is.EqualTo(new[] { "inhibit" }));
        });
    }

    /// <summary>
    /// A refused start whose inhibit never comes back waits two seconds for it and no longer, then throws its refusal
    /// with that failure beneath it.
    /// </summary>
    [Test]
    public async Task ARefusedStart_WithAnInhibitThatNeverComesBack_StillThrowsItsRefusal()
    {
        var letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var lights = new HeldLights(held: false) { InhibitHeldUntil = letGo.Task };
        await using var service = CompleteCamera.Create(new PretendCamera())
            .WithInfraredLights(_ => lights)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        try
        {
            // The start has a thread of its own, or an inhibit that blocks its caller would block the test.
            var starting = Task.Run(() => service.StartAsync());
            var refused = await CaughtAsync(starting.WaitAsync(TimeSpan.FromSeconds(10)));

            Assert.Multiple(() =>
            {
                Assert.That(refused?.Message,
                    Is.EqualTo(MessageText.Template(DeviceServiceStartMessage.NoAddressToCheck)));
                Assert.That(refused?.InnerException?.Message,
                    Does.StartWith("the lights didn't answer within 00:00:02"));
                Assert.That(lights.Asked, Is.EqualTo(new[] { "inhibit" }));
            });
        }
        finally
        {
            letGo.SetResult();
        }
    }

    /// <summary>
    /// A stop during qualification fails the start: the app is stopped first, then the same orderly stop, which
    /// inhibits the lights and waits for the abandoned attempt within its own bound, and the caller hears why.
    /// </summary>
    [Test]
    public async Task AStopDuringQualification_StopsTheAppThenTheLights()
    {
        var lights = new HeldLights();
        await using var service = CompleteCamera.Create(new PretendCamera(), "--OrderlyStop:Deadline=00:00:00.200")
            .WithInfraredLights(_ => lights)
            .WithWebHost(web => web.UseTestServer())
            .Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        var lifetime = service.Services.GetRequiredService<IHostApplicationLifetime>();

        var starting = service.StartAsync();
        while (lights.Asked.Count == 0)
            await Task.Delay(1);
        lifetime.StopApplication();
        var failed = await CaughtAsync(starting.WaitAsync(TimeSpan.FromSeconds(10)));

        // The start's own cancellation comes first, and the attempt that never ended within the stop's bound beside it.
        var failures = (failed as AggregateException)?.InnerExceptions;
        Assert.Multiple(() =>
        {
            Assert.That(failures?[0], Is.InstanceOf<OperationCanceledException>());
            Assert.That(failures, Has.Count.EqualTo(2));
            Assert.That(lifetime.ApplicationStopped.IsCancellationRequested, Is.True);
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "inhibit" }));
        });
    }

    /// <summary>A deadline the device's clock can't make is refused, and one it can make passes.</summary>
    [TestCase("00:00:00", false)]
    [TestCase("00:00:10", true)]
    public void TheDeadline_IsChecked(string deadline, bool passes)
    {
        var options = new QualificationOptions { Deadline = TimeSpan.Parse(deadline) };

        var result = new QualificationOptionsValidator().Validate(null, options);

        Assert.That(result.Succeeded, Is.EqualTo(passes));
    }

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
}

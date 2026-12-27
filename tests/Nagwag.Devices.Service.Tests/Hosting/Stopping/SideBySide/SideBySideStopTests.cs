using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Qualification;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping.SideBySide;

/// <summary>
/// Every part gets its own stop at the same moment, so one that takes long, hangs or blocks its thread takes no time
/// from the others, and only its own failure is told.
/// </summary>
public sealed class SideBySideStopTests
{
    private StopRig _rig = null!;
    private TaskCompletionSource _letGo = null!;

    /// <summary>A fresh rig, and nothing let go yet.</summary>
    [SetUp]
    public void SetUp()
    {
        _rig = new StopRig();
        _letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Whatever still blocks a thread is let go, and the rig goes.</summary>
    [TearDown]
    public void TearDown()
    {
        _letGo.TrySetResult();
        _rig.Dispose();
    }

    /// <summary>
    /// A photo that hangs until it is killed and gone at 9 s, and one that ends by itself at 4.1 s, leave the sensor
    /// and the lights the time they need: the run ends with the photo, and nobody is said to have failed.
    /// </summary>
    [TestCase(9.0, CameraCause.TimedOut)]
    [TestCase(4.1, null)]
    public async Task APhotoThatRunsOn_TakesNoTimeFromTheOthers(double seconds, CameraCause? killedFor)
    {
        var photoGoneAfter = TimeSpan.FromSeconds(seconds);

        // The real camera's driver, with a photo under way that takes no notice of being called off.
        var hardware = new PretendCameraHardware();
        var watch = QuietWatch.BuildOver(new CameraHeat(HeatLimits.Highest, _rig.Clock));
        var driver = new CameraDriver(hardware, watch, new CameraLog(NullLogger<CameraLog>.Instance), _rig.Clock);
        await driver.QualifyAsync(CancellationToken.None);
        var held = hardware.HoldPastItsCallOff();
        var photo = driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await held.Reached.WaitAsync(StopRig.Patience);

        var camera = new ScriptedStop(_rig.Clock, driver.StopAsync);
        var sensor = ScriptedStop.Taking(_rig.Clock, TimeSpan.FromSeconds(1.5));
        var lightsStop = ScriptedStop.Taking(_rig.Clock, TimeSpan.FromSeconds(2));
        var lights = new HeldLights(held: false) { ScriptedAs = lightsStop };
        var stop = await _rig.StopAfterQualifyingAsync(lights, DriversOf(camera, sensor));

        // Each move of the clock waits for what should have ended by then, so no end is read a moment too late.
        var stopping = StopRig.Begin(stop);
        await StopRig.EndsAsync(Task.WhenAll(camera.UnderWay, sensor.UnderWay, lightsStop.UnderWay));
        _rig.Clock.Advance(TimeSpan.FromSeconds(1.5));
        await StopRig.EndsAsync(sensor.Ended);
        _rig.Clock.Advance(TimeSpan.FromSeconds(0.5));
        await StopRig.EndsAsync(lightsStop.Ended);
        _rig.Clock.Advance(photoGoneAfter - TimeSpan.FromSeconds(2));
        End(held, killedFor);
        await StopRig.EndsAsync(camera.Ended);
        var endedWithThePhoto = await StopRig.EndsAsync(stopping);

        // A stop still going has only what is left of the deadline.
        _rig.Clock.Advance(StopRig.Deadline - photoGoneAfter);
        var failures = await stopping.WaitAsync(StopRig.Patience);
        await Task.WhenAny(photo);

        Assert.Multiple(() =>
        {
            Assert.That(sensor.EndedAfter, Is.EqualTo(TimeSpan.FromSeconds(1.5)), "the sensor's stop");
            Assert.That(lightsStop.EndedAfter, Is.EqualTo(TimeSpan.FromSeconds(2)), "the lights' stop");
            Assert.That(camera.EndedAfter, Is.EqualTo(photoGoneAfter), "the camera's stop");
            Assert.That(endedWithThePhoto, Is.True, "the run went on after its last stop had ended");
            Assert.That(failures, Is.Empty);
            Assert.That(_rig.Log.Lines, Is.Empty);
            Assert.That(_rig.Register.Parts.Select(health => health.Reason),
                Has.None.EqualTo(PartReason.DriverTimedOut));
        });
    }

    /// <summary>
    /// When the lights never say that they are dark, a photo that hangs until it is killed and gone at 9 s still ends
    /// in time: only the lights' failure is told, and the camera isn't marked down.
    /// </summary>
    [Test]
    public async Task LightsThatNeverGoDark_StillLeaveAHangingPhotoItsTime()
    {
        var hardware = new PretendCameraHardware();
        var watch = QuietWatch.BuildOver(new CameraHeat(HeatLimits.Highest, _rig.Clock));
        var driver = new CameraDriver(hardware, watch, new CameraLog(NullLogger<CameraLog>.Instance), _rig.Clock);
        await driver.QualifyAsync(CancellationToken.None);
        var held = hardware.HoldPastItsCallOff();
        var photo = driver.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        await held.Reached.WaitAsync(StopRig.Patience);
        var camera = new ScriptedStop(_rig.Clock, driver.StopAsync);
        var sensor = ScriptedStop.AtOnce(_rig.Clock);
        var lights = new HeldLights(held: false)
        {
            InhibitHeldUntil = _letGo.Task,
            ScriptedAs = ScriptedStop.AtOnce(_rig.Clock)
        };
        var stop = await _rig.StopAfterQualifyingAsync(lights, DriversOf(camera, sensor));

        // Two seconds go to the lights that don't answer, and the photo has the other seven of its nine.
        var stopping = StopRig.Begin(stop);
        await ControllerRig.UntilAsync(() => lights.Asked.Contains("inhibit"), "The inhibit");
        _rig.Clock.Advance(TimeSpan.FromSeconds(2));
        await camera.UnderWay.WaitAsync(StopRig.Patience);
        _rig.Clock.Advance(TimeSpan.FromSeconds(7));
        End(held, CameraCause.TimedOut);
        var ended = await StopRig.EndsAsync(stopping);
        await Task.WhenAny(photo);

        Assert.That(ended, Is.True, "the run went on after the photo was gone");
        Assert.Multiple(() =>
        {
            Assert.That(camera.EndedAfter, Is.EqualTo(TimeSpan.FromSeconds(9)), "the camera's stop");
            Assert.That(_rig.Log.Lines.Select(line => line.Text), Is.EqualTo(new[]
            {
                """
                The lights' inhibit failed at the stop: TimeoutException: the lights didn't answer within 00:00:02, so
                nobody can say that they are dark
                """.ReplaceLineEndings(" ")
            }));
            Assert.That(_rig.Register.Parts.Select(health => health.Reason),
                Has.None.EqualTo(PartReason.DriverTimedOut));
        });
        Assert.That(await stopping, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A stop of the lights that never ends keeps nobody waiting: the camera and the sensor stop before the clock
    /// moves, and at the deadline only the lights' failure is told.
    /// </summary>
    [Test]
    public async Task ALightsStopThatNeverEnds_HoldsUpNobody()
    {
        var camera = ScriptedStop.AtOnce(_rig.Clock);
        var sensor = ScriptedStop.AtOnce(_rig.Clock);
        var lightsStop = new ScriptedStop(_rig.Clock, _ => _letGo.Task);
        var lights = new HeldLights(held: false) { ScriptedAs = lightsStop };
        var stop = await _rig.StopAfterQualifyingAsync(lights, DriversOf(camera, sensor));

        var stopping = StopRig.Begin(stop);
        var othersStopped = await StopRig.EndedAndNotedAsync(camera.Ended, sensor.Ended);
        _rig.Clock.Advance(StopRig.Deadline);
        var failures = await stopping.WaitAsync(StopRig.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(othersStopped, Is.True, "the others waited for the lights' stop");
            Assert.That(failures, Has.Count.EqualTo(1));
            Assert.That(_rig.Log.Lines, Has.Count.EqualTo(1));
            Assert.That(_rig.Log.Lines.Select(line => line.Text), Has.All.StartsWith("The lights' stop didn't finish"));
        });
    }

    /// <summary>
    /// When the sensor's stop fails first and the lights' after it, both are told, and the lights' stands first, so
    /// what matters most is read first.
    /// </summary>
    [Test]
    public async Task TwoFailures_AreToldInOneOrder_TheLightsFirst()
    {
        var failLights = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sensor = new ScriptedStop(_rig.Clock, _ => Task.FromException(new IOException("the link's own close")));
        var lights = new HeldLights(held: false)
        {
            ScriptedAs = new ScriptedStop(_rig.Clock, _ => failLights.Task)
        };
        var stop = await _rig.StopAfterQualifyingAsync(lights, DriversOf(ScriptedStop.AtOnce(_rig.Clock), sensor));

        var stopping = StopRig.Begin(stop);
        await ControllerRig.UntilAsync(() => _rig.Log.Lines.Count == 1, "The sensor's failure in the log");
        failLights.SetException(new IOException("the lights' own bus"));
        var failures = await stopping.WaitAsync(StopRig.Patience);

        Assert.That(failures.Select(failure => failure.Message),
            Is.EqualTo(new[] { "the lights' own bus", "the link's own close" }));
    }

    /// <summary>
    /// A stop that blocks the thread it was asked on, the first driver's or the lights' own, still lets every other
    /// one end before the clock moves, and at the deadline its failure alone is told.
    /// </summary>
    [TestCase(false, "The stop of the driver for camera_module, head_position didn't finish")]
    [TestCase(true, "The lights' stop didn't finish")]
    public async Task AStopThatBlocksItsThread_HoldsUpNobody(bool blocksTheLights, string told)
    {
        var blocked = ScriptedStop.Blocking(_rig.Clock, _letGo.Task);
        var free = ScriptedStop.AtOnce(_rig.Clock);
        var sensor = ScriptedStop.AtOnce(_rig.Clock);
        var lights = new HeldLights(held: false) { ScriptedAs = blocksTheLights ? blocked : free };
        var stop = await _rig.StopAfterQualifyingAsync(lights, DriversOf(blocksTheLights ? free : blocked, sensor));

        var stopping = StopRig.Begin(stop);
        var othersStopped = await StopRig.EndedAndNotedAsync(free.Ended, sensor.Ended);
        _rig.Clock.Advance(StopRig.Deadline);
        var ended = await StopRig.EndsAsync(stopping);
        var failures = ended ? await stopping : [];

        Assert.Multiple(() =>
        {
            Assert.That(othersStopped, Is.True, "the others waited for the blocked stop");
            Assert.That(ended, Is.True, "the run waited for the blocked stop past the deadline");
            Assert.That(failures, Has.Count.EqualTo(1));
            Assert.That(_rig.Log.Lines, Has.Count.EqualTo(1));
            Assert.That(_rig.Log.Lines.Select(line => line.Text), Has.All.StartsWith(told));
        });
    }

    /// <summary>The device's two drivers with a stop of their own, the camera's first.</summary>
    private static StoppingDriver[] DriversOf(ScriptedStop camera, ScriptedStop sensor) =>
        [new(camera, ICamera.Parts), new(sensor, IPresenceSensor.Parts)];

    /// <summary>Ends the held photo: killed for this cause, or by itself, with its picture.</summary>
    private static void End(HeldCapture held, CameraCause? killedFor)
    {
        if (killedFor is { } cause)
        {
            held.Fail(cause);
            return;
        }

        held.Release();
    }
}

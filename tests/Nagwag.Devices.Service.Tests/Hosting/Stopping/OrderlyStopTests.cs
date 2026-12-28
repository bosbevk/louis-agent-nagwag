using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Qualification;
using Nagwag.Devices.Service.Tests.Hosting.Stopping.SideBySide;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping;

/// <summary>
/// The device's own stop, after the host's: the lights' inhibit first, then the stop of lights that qualified in this
/// start, and the abandoned attempts, all within one deadline on the device's clock and no longer.
/// </summary>
public sealed class OrderlyStopTests
{
    private StopRig _rig = null!;

    /// <summary>A fresh rig for each test.</summary>
    [SetUp]
    public void SetUp() => _rig = new StopRig();

    /// <summary>The rig goes with its test.</summary>
    [TearDown]
    public void TearDown() => _rig.Dispose();

    /// <summary>Lights that qualified are inhibited first, then stopped.</summary>
    [Test]
    public async Task QualifiedLights_AreInhibitedFirst_ThenStopped()
    {
        var lights = new HeldLights(held: false);
        var stop = await _rig.StopAfterQualifyingAsync(lights, []);

        var failures = await stop.RunAsync().WaitAsync(StopRig.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified", "inhibit", "stop" }));
            Assert.That(failures, Is.Empty);
        });
    }

    /// <summary>An inhibit that fails is logged and handed back, and the lights' stop is still asked.</summary>
    [Test]
    public async Task AFailedInhibit_IsHandedBack_AndTheLightsStillStop()
    {
        var lights = new HeldLights(held: false) { InhibitFails = true };
        var stop = await _rig.StopAfterQualifyingAsync(lights, []);

        var failures = await stop.RunAsync().WaitAsync(StopRig.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "qualified", "inhibit", "stop" }));
            Assert.That(failures, Has.Count.EqualTo(1));
            Assert.That(_rig.Log.Lines, Has.Count.EqualTo(1));
        });
    }

    /// <summary>
    /// Lights that never qualified are inhibited as the start leaves them out and once more at the stop, and their own
    /// stop is never asked. Their abandoned attempt, never completing, is logged and handed back as a failure.
    /// </summary>
    [Test]
    public async Task LightsThatNeverQualified_AreOnlyInhibited()
    {
        var lights = new HeldLights();
        var sensor = ScriptedStop.AtOnce(_rig.Clock);
        var stop = await _rig.StopAfterQualifyingAsync(lights, [new StoppingDriver(sensor, IPresenceSensor.Parts)],
            walkAway: true);

        // Every stop begins after the inhibit, so once the sensor's has ended the inhibit has come back.
        var stopping = stop.RunAsync();
        await StopRig.EndedAndNotedAsync(sensor.Ended);
        _rig.Clock.Advance(StopRig.Deadline);
        var failures = await stopping.WaitAsync(StopRig.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(lights.Asked, Is.EqualTo(new[] { "qualify", "inhibit", "inhibit" }));
            Assert.That(_rig.Log.Lines, Has.Count.EqualTo(1));
            Assert.That(failures, Has.Count.EqualTo(1));
        });
    }

    /// <summary>A stop of the lights that hangs is walked away from at the deadline, logged and handed back.</summary>
    [Test]
    public async Task AHungStop_IsWalkedAwayFrom_AtTheDeadline()
    {
        var lights = new HeldLights(held: false) { StopHangs = true };
        var stop = await _rig.StopAfterQualifyingAsync(lights, []);

        var stopping = stop.RunAsync();
        await ControllerRig.UntilAsync(() => lights.Asked.Contains("stop"), "The lights' stop");
        var waited = !stopping.IsCompleted;
        _rig.Clock.Advance(StopRig.Deadline);
        var failures = await stopping.WaitAsync(StopRig.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(waited, Is.True);
            Assert.That(_rig.Log.Lines, Has.Count.EqualTo(1));
            Assert.That(failures, Has.Count.EqualTo(1));
        });
    }
}

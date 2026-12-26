using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.Qualification;

namespace Nagwag.Devices.Service.Tests.Hosting.Stopping.SideBySide;

/// <summary>
/// The lights are held dark before any stop begins, for at most two seconds, so a stop never runs while they may still
/// be on without having waited, and lights that never answer can't keep the device from stopping.
/// </summary>
public sealed class HeldDarkFirstTests
{
    /// <summary>The longest the stop waits for the lights to be held dark.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(2);

    private StopRig _rig = null!;
    private TaskCompletionSource _letGo = null!;
    private ScriptedStop _camera = null!;
    private ScriptedStop _sensor = null!;
    private HeldLights _lights = null!;

    /// <summary>Lights whose inhibit is held until the test lets it go, and two drivers that stop at once.</summary>
    [SetUp]
    public void SetUp()
    {
        _rig = new StopRig();
        _letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _camera = ScriptedStop.AtOnce(_rig.Clock);
        _sensor = ScriptedStop.AtOnce(_rig.Clock);
        _lights = new HeldLights(held: false)
        {
            InhibitHeldUntil = _letGo.Task,
            ScriptedAs = ScriptedStop.AtOnce(_rig.Clock)
        };
    }

    /// <summary>The held inhibit is let go, so its thread goes too, and the rig goes.</summary>
    [TearDown]
    public void TearDown()
    {
        _letGo.TrySetResult();
        _rig.Dispose();
    }

    /// <summary>
    /// No stop begins, the lights' own neither, until the lights are held dark; then every one does.
    /// </summary>
    [Test]
    public async Task NoStopBegins_BeforeTheLightsAreHeldDark()
    {
        var stop = await StopAsync();

        var stopping = StopRig.Begin(stop);
        await UntilTheInhibitIsAskedAsync();

        // Nothing ends here when all is well; a stop begun beside the inhibit would have been asked by now.
        await Task.Delay(StopRig.Moment);
        var begunWhileHeld = Begun();
        _letGo.SetResult();
        var failures = await stopping.WaitAsync(StopRig.Patience);

        Assert.Multiple(() =>
        {
            Assert.That(begunWhileHeld, Is.Empty);
            Assert.That(Begun(), Is.EqualTo(new[] { "lights", "camera", "sensor" }));
            Assert.That(failures, Is.Empty);
        });
    }

    /// <summary>
    /// An inhibit that never comes back is given up on at two seconds and not a tick sooner; every stop then begins,
    /// the lights' own too, and only that failure is told.
    /// </summary>
    [Test]
    public async Task AnInhibitThatNeverComesBack_IsWaitedForTwoSeconds_ThenEveryStopBegins()
    {
        var stop = await StopAsync();

        var stopping = StopRig.Begin(stop);
        await UntilTheInhibitIsAskedAsync();
        _rig.Clock.Advance(Longest - StopRig.Tick);

        // Nothing ends here when all is well; a wait given up too soon would have begun a stop by now.
        await Task.Delay(StopRig.Moment);
        var begunTooSoon = Begun();
        _rig.Clock.Advance(StopRig.Tick);
        var ended = await StopRig.EndsAsync(stopping);
        var failures = ended ? await stopping : [];

        Assert.Multiple(() =>
        {
            Assert.That(begunTooSoon, Is.Empty);
            Assert.That(ended, Is.True, "the stop still waited for the inhibit");
            Assert.That(Begun(), Is.EqualTo(new[] { "lights", "camera", "sensor" }));
            Assert.That(failures, Has.Count.EqualTo(1));
            Assert.That(_rig.Log.Lines.Select(line => line.Text), Is.EqualTo(new[]
            {
                """
                The lights' inhibit failed at the stop: TimeoutException: the lights didn't answer within 00:00:02, so
                nobody can say that they are dark
                """.ReplaceLineEndings(" ")
            }));
        });
    }

    /// <summary>The stop of a device with these lights and both drivers, the lights qualified.</summary>
    private Task<OrderlyStop> StopAsync() => _rig.StopAfterQualifyingAsync(_lights,
    [
        new StoppingDriver(_camera, ICamera.Parts),
        new StoppingDriver(_sensor, IPresenceSensor.Parts)
    ]);

    /// <summary>Waits until the stop has asked for the lights to be held dark.</summary>
    private Task UntilTheInhibitIsAskedAsync() =>
        ControllerRig.UntilAsync(() => _lights.Asked.Contains("inhibit"), "The inhibit");

    /// <summary>Whose stop has begun by now.</summary>
    private List<string> Begun()
    {
        List<string> begun = [];
        if (_lights.Asked.Contains("stop"))
            begun.Add("lights");
        if (_camera.UnderWay.IsCompleted)
            begun.Add("camera");
        if (_sensor.UnderWay.IsCompleted)
            begun.Add("sensor");
        return begun;
    }
}

using System.Reflection;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Testing.Camera.Contract;
using Nagwag.Devices.Contract.Testing.Camera.Rigs;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.IntegrationTests.Bench;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Settings;
using Nagwag.Devices.Service.Settings.Stills;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Builders;
using static Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.BenchCameraRig;
using static Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.StagedCameraRig;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench;

/// <summary>
/// The bench's camera rig takes its stills as the device service does, gives every wait an end, and leaves no child
/// behind without saying so. All of it is tried on children that are no processes.
/// </summary>
[Category("Integration")]
public sealed class BenchCameraRigTests
{
    private const int Other = 202;

    /// <summary>The shortest time a timer can tell apart.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(1);

    /// <summary>A short real wait, in which something that nothing held would have ended.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>How long a usual still may take, the first of a start and any after it alike.</summary>
    private static readonly TimeSpan StillTime = TimeSpan.FromSeconds(7);

    /// <summary>How long a killed child gets to go.</summary>
    private static readonly TimeSpan Reap = TimeSpan.FromSeconds(2);

    /// <summary>Everything a check can ask of a camera, and how long each may take.</summary>
    private static readonly Dictionary<string, (TimeSpan Deadline, Func<ICamera, Task> Ask)> Calls = new()
    {
        [nameof(ICamera.CaptureAsync)] =
            (TimeSpan.FromSeconds(10), camera => camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None)),
        [nameof(ICamera.ReadSceneLightAsync)] =
            (TimeSpan.FromSeconds(10), camera => camera.ReadSceneLightAsync(CancellationToken.None)),
        [nameof(ICamera.AimAtAsync)] =
            (TimeSpan.FromSeconds(5), camera => camera.AimAtAsync(AimAngles.Home, CancellationToken.None)),
        [nameof(ICamera.CheckHealthAsync)] =
            (TimeSpan.FromSeconds(5), camera => camera.CheckHealthAsync(CancellationToken.None)),
        [nameof(ICamera.Aim)] = (TimeSpan.FromSeconds(5), camera => Task.Run(() => camera.Aim)),
        [nameof(ICamera.Reach)] = (TimeSpan.FromSeconds(5), camera => Task.Run(() => camera.Reach)),
        [nameof(ICamera.Limits)] = (TimeSpan.FromSeconds(5), camera => Task.Run(() => camera.Limits)),
        [nameof(ICamera.MayKeepItsModuleOpen)] =
            (TimeSpan.FromSeconds(5), camera => Task.Run(() => camera.MayKeepItsModuleOpen))
    };

    private BenchCaseScene _scene = null!;

    /// <summary>What a call that hangs waits for, deaf to its token.</summary>
    private TaskCompletionSource _held = null!;

    /// <summary>What the camera told a case's check, or none when it gave its picture or was never asked.</summary>
    private PartFailedException? _checksFailure;

    /// <summary>The names of everything a check can ask, each a case of its own.</summary>
    private static IEnumerable<string> CallNames => Calls.Keys;

    /// <summary>What stands around the rig built last, or the next one.</summary>
    private static Stage Around => StagedCameraRig.Current;

    /// <summary>A camera that works, on the clock its case is on, and nobody on its nodes.</summary>
    [SetUp]
    public void SetTheScene()
    {
        _scene = new BenchCaseScene();
        _held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _checksFailure = null;
        StagedCameraRig.Current = new Stage { Time = _scene.Clock };
    }

    /// <summary>Lets go of whatever still hangs.</summary>
    [TearDown]
    public void ClearTheScene()
    {
        _held.TrySetResult();
        _scene.Dispose();
    }

    /// <summary>The stills are the service's own, inside the driver's own limits.</summary>
    [Test]
    public void TheBenchCameraRig_TakesTheDriversLimitsAndTheServicesStillSettings()
    {
        _ = new StagedCameraRig();

        Assert.That(Around.MadeWith,
            Is.EqualTo((new CameraStillOptions().ToSettings(), RpicamLimits.Provisional)));
    }

    /// <summary>
    /// The one rig the contract runs on is the camera's, and each of its waits is as long as the service allows. A
    /// whole check gets 25 seconds, and whoever moves a deadline of the service looks at that again.
    /// </summary>
    [Test]
    public void TheBenchCameraRig_TakesTheServicesDeadlines()
    {
        var service = new CameraOptions();
        var fixtures = typeof(BenchCameraContractTests<>).GetCustomAttributes<TestFixtureAttribute>();

        Assert.Multiple(() =>
        {
            Assert.That(fixtures.Select(fixture => fixture.Arguments[0]), Is.EqualTo(new[] { typeof(BenchCameraRig) }));
            Assert.That(BenchCameraRig.Part, Is.EqualTo(BenchPart.Camera));
            Assert.That((CaptureDeadline, AimDeadline, CheckDeadline),
                Is.EqualTo((service.CaptureDeadline, service.AimDeadline, new HealthOptions().CheckDeadline)));
            Assert.That((QualifyDeadline, WholeCheckDeadline, StopDeadline),
                Is.EqualTo((new QualificationOptions().Deadline, TimeSpan.FromSeconds(25),
                    new OrderlyStopOptions().Deadline)));
        });
    }

    /// <summary>
    /// A rig over the board's own camera can be built and stopped on a machine that has none, since no program is
    /// started before it proves its hardware.
    /// </summary>
    [Test]
    public async Task ARealRigThatWasOnlyBuilt_CanBeStopped()
    {
        var rig = new BenchCameraRig();

        await AssertItEndsAsync(rig.StopAsync(CancellationToken.None), "the rig stops");

        Assert.That((rig.HasCallsRunning, rig.Clock), Is.EqualTo((false, TimeProvider.System)));
    }

    /// <summary>Building a rig takes no still, and one that never took any still lets its hardware go.</summary>
    [Test]
    public async Task ARigThatWasOnlyBuilt_HasStartedNothing()
    {
        var rig = new StagedCameraRig();

        await AssertItEndsAsync(rig.StopAsync(CancellationToken.None), "the rig stops");

        Assert.That(Around.Children, Is.Empty);
        AssertTheHardwareIsLetGo();
    }

    /// <summary>Nobody can stop a rig that broke while it was built, so it lets the hardware go itself.</summary>
    [Test]
    public void ARigThatBreaksWhileBuilt_LeavesNothing()
    {
        var failure = new IOException("no driver");
        StagedCameraRig.Current = new Stage { MakeDriver = (_, _) => throw failure };

        Assert.That(() => new StagedCameraRig(), Throws.Exception.SameAs(failure));

        Assert.That(Around.Children, Is.Empty);
        AssertTheHardwareIsLetGo();
    }

    /// <summary>
    /// A still that hangs when the rig is stopped keeps its own time: its child is killed once that is over and not
    /// before, and the stop comes back only when it is gone.
    /// </summary>
    [Test]
    public async Task AStillThatHangs_IsWaitedForByTheStop_UntilItsOwnTimeIsOver()
    {
        Around.Script = started => started == 1 ? ChildScript.GivesAStill : ChildScript.EndsAtItsKill;
        var rig = new StagedCameraRig();
        await AssertItEndsAsync(rig.QualifyAsync(CancellationToken.None), "the rig is ready");
        await _scene.Clock.UntilWaitedForAsync(StillTime);
        var still = rig.Camera.CaptureAsync(PictureRequest.Usual, CancellationToken.None);
        Assert.That(() => Around.Children.Count, Is.EqualTo(2).After(5000, 5), "children started");
        Assert.That(rig.HasCallsRunning, "the still is under way");
        var child = Around.Children.Last();

        var stopping = rig.StopAsync(CancellationToken.None);
        await Task.WhenAny(stopping, Task.Delay(Moment));
        Assert.That((child.WasKilled, stopping.IsCompleted), Is.EqualTo((false, false)), "while it has time");
        await _scene.Clock.LetPassAsync(StillTime);
        await AssertItEndsAsync(stopping, "the rig stops");

        Assert.That((child.WasKilled, child.HasExited, child.IsLetGo), Is.EqualTo((true, true, true)));
        await AssertItEndsAsync(Task.WhenAny(still), "the still ends");
        Assert.That((still.Exception?.InnerException as PartFailedException)?.Reason,
            Is.EqualTo(PartReason.NoResponse));
        Assert.That(() => rig.HasCallsRunning, Is.False.After(5000, 5), "the still has ended");
    }

    /// <summary>
    /// The hardware is kept until the driver has really stopped, since letting it go kills no child of its own.
    /// </summary>
    [Test]
    public async Task TheBenchCameraRig_StopsTheDriverAndWaits()
    {
        var rig = RigOver(new ScriptedCamera { Stop = _ => _held.Task });
        var stopping = rig.StopAsync(CancellationToken.None);

        await Task.WhenAny(stopping, Task.Delay(Moment));
        Assert.That(stopping.IsCompleted, Is.False);
        await AssertItEndsAsync(Around.Hardware!.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None),
            "it isn't let go yet");

        _held.SetResult();
        await AssertItEndsAsync(stopping, "the rig stops");
        AssertTheHardwareIsLetGo();
    }

    /// <summary>A driver that can't stop says so through the rig, and its hardware is still let go.</summary>
    [Test]
    public async Task ADriverThatCantStop_SaysSoThroughTheRig()
    {
        var failure = new PartFailedException(DevicePart.CameraModule, PartReason.HardwareFault);
        var rig = RigOver(new ScriptedCamera { Stop = _ => Task.FromException(failure) });
        var stopping = rig.StopAsync(CancellationToken.None);

        await AssertItEndsAsync(Task.WhenAny(stopping), "the rig's stop ends");

        Assert.That(stopping.Exception?.InnerException, Is.SameAs(failure));
        AssertTheHardwareIsLetGo();
    }

    /// <summary>Whoever only lets the rig go waits no longer for a stop that hangs than its deadline.</summary>
    [Test]
    public async Task LettingTheRigGo_StopsItWithinTheDeadline()
    {
        var rig = RigOver(new ScriptedCamera { Stop = _ => _held.Task });
        var going = rig.DisposeAsync().AsTask();

        await _scene.Clock.LetPassAsync(StopDeadline);

        await AssertItEndsAsync(Task.WhenAny(going), "the wait ends");
        Assert.That(going.Exception?.InnerException, Is.InstanceOf<TimeoutException>());
    }

    /// <summary>
    /// Whatever a check asks, it is let go at that call's own deadline, and the rig says that the call still runs until
    /// it has ended.
    /// </summary>
    [TestCaseSource(nameof(CallNames))]
    public async Task TheBoundedRoles_PassEveryCallThroughTheBound(string name)
    {
        var (deadline, ask) = Calls[name];
        var rig = RigOver(new ScriptedCamera { Hold = () => _held.Task });
        var asked = ask(rig.Camera);
        await _scene.Clock.UntilWaitedForAsync(deadline);

        _scene.Clock.Advance(deadline - Tick);
        await Task.WhenAny(asked, Task.Delay(Moment));
        Assert.That((asked.IsCompleted, rig.HasCallsRunning), Is.EqualTo((false, true)), "a tick before");

        _scene.Clock.Advance(Tick);
        await AssertItEndsAsync(Task.WhenAny(asked), "the caller is let go");
        Assert.That(asked.Exception?.InnerException, Is.InstanceOf<TimeoutException>());
        Assert.That(rig.HasCallsRunning, "the call still runs");

        _held.SetResult();
        Assert.That(() => rig.HasCallsRunning, Is.False.After(5000, 5), "the call has ended");
    }

    /// <summary>The calls tried above are all there are, so a new member of the camera asks for its deadline.</summary>
    [Test]
    public void EverythingACameraCanBeAsked_IsTried()
    {
        var members = typeof(ICamera).GetInterfaces().Append(typeof(ICamera))
            .SelectMany(role => role.GetMembers(BindingFlags.Public | BindingFlags.Instance))
            .Where(member => member is not MethodInfo { IsSpecialName: true });

        Assert.That(CallNames, Is.EquivalentTo(members.Select(member => member.Name)));
    }

    /// <summary>
    /// The rig names every media and video file of the folder it is given, whatever its number, and nothing else that
    /// is there.
    /// </summary>
    [Test]
    public void TheBenchCameraRig_HandsTheReaderTheCamerasNodes()
    {
        foreach (string name in new[] { "vchiq", "video31", "v4l-subdev0", "media7" })
            _scene.Planted.Write($"cameras/{name}", "");
        _scene.Planted.Write("none/v4l-subdev0", "");
        string root = _scene.Planted.PathOf("cameras");

        Assert.Multiple(() =>
        {
            Assert.That(Nodes(root),
                Is.EqualTo(new[] { Path.Combine(root, "media7"), Path.Combine(root, "video31") }));
            Assert.That(Nodes(_scene.Planted.PathOf("none")), Is.Empty);
        });
    }

    /// <summary>With no camera on the board a case is Failed at its first look, and nothing is built.</summary>
    [Test]
    public async Task ABoardWithNoCamera_FailsTheCase_WithNoRigBuilt()
    {
        File.Delete(_scene.Planted.PathOf(PlantedProcesses.Video));

        var result = await _scene.RunAsync<StagedCameraRig>();

        result.AssertFailedSaying("StagedCameraRig names no node in", _scene.Planted.PathOf("dev"));
        Assert.That(Around.DriversBuilt, Is.Zero);
    }

    /// <summary>While somebody else has one of the camera's nodes, no driver is built and no still is taken.</summary>
    [TestCase("media0")]
    [TestCase("video0")]
    public async Task ANodeSomebodyHas_KeepsTheDriverFromBeingBuilt(string node)
    {
        _scene.Planted.Write($"dev/{node}", "");
        string path = _scene.Planted.PathOf($"dev/{node}");
        _scene.Planted.WriteProcess(Other, "python3", mapped: [path]);

        var result = await _scene.RunAsync<StagedCameraRig>();

        Assert.That((result.Status, Around.DriversBuilt), Is.EqualTo((TestStatus.Inconclusive, 0)));
        Assert.That(result.Message, Does.Contain($"pid {Other}").And.Contain(path));
    }

    /// <summary>
    /// A child that no kill can end fails its case with both failures, the check's or the qualification's and the
    /// stop's, and the camera runs no more in this run. Another part still does.
    /// </summary>
    [TestCase(1, null)]
    [TestCase(2, PartReason.CannotClose)]
    public async Task ACameraChildThatIgnoresItsKill_FailsTheCase_ThenTheCameraIsNotRun(int still,
        PartReason? checksReason)
    {
        Around.Script = started => started == still ? ChildScript.OutlivesItsKill : ChildScript.GivesAStill;
        var running = StartACapture();
        await LetTheStillsTimePassAsync(still);
        // The reap's time runs from before the kill. Its length is no sign, since the heat's first reads wait as long.
        Assert.That(() => Around.Children.LastOrDefault()?.WasKilled, Is.True.After(10_000, 1), "the child is killed");
        _scene.Clock.Advance(Reap);

        var result = await _scene.InTimeAsync(running);

        result.AssertFailedSaying("more than one thing went wrong", "StagedCameraRig wasn't left stopped and free",
            "StopFailed, and a child the driver couldn't reap may still hold it");
        Assert.That(_checksFailure?.Reason, Is.EqualTo(checksReason));
        Assert.That(result.Output, Does.Contain("still_failed unreapable").And.Contain("child_outlived_stop"));
        var child = Around.Children.Last();
        Assert.That((child.WasKilled, child.HasExited), Is.EqualTo((true, false)), "killed, gone");

        await _scene.AssertItIsSpentAsync<StagedCameraRig>(SpentReason.StopFailed);
        Assert.That((Around.DriversBuilt, Around.Children.Count), Is.EqualTo((1, still)), "drivers, children");
        await _scene.AssertTheNextCasePassesAsync<PretendRig.PinsRig>();
    }

    /// <summary>
    /// A child that hangs but does end at its kill fails its case all the same, and the next camera case runs: a child
    /// that was seen gone never spends the camera.
    /// </summary>
    [TestCase(1, null)]
    [TestCase(2, PartReason.NoResponse)]
    public async Task ACameraChildThatEndsAtItsKill_FailsTheCase_ButTheCameraRunsOn(int still,
        PartReason? checksReason)
    {
        Around.Script = started => started == still ? ChildScript.EndsAtItsKill : ChildScript.GivesAStill;
        var running = StartACapture();
        await LetTheStillsTimePassAsync(still);

        var result = await _scene.InTimeAsync(running);

        Assert.That((result.Status, _checksFailure?.Reason), Is.EqualTo((TestStatus.Failed, checksReason)),
            result.Message);
        Assert.That(result.Output, Does.Contain("still_failed timed_out").And.Not.Contain("child_outlived_stop"));
        Assert.That(_scene.Spent.ReasonFor(BenchPart.Camera), Is.Null);
        await _scene.AssertTheNextCasePassesAsync<StagedCameraRig>();
        Assert.That(Around.DriversBuilt, Is.EqualTo(2));
    }

    /// <summary>What the driver notes carries the time on the rig's own clock, in UTC.</summary>
    [Test]
    public async Task WhatTheDriverNotes_CarriesTheRigsTime()
    {
        _scene.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 22, 18, 30, 0, TimeSpan.Zero));
        var camera = new PretendCameraHardware();
        camera.SetSensorTime(null);
        StagedCameraRig.Current = new Stage
        {
            Time = _scene.Clock,
            MakeDriver = (_, time) => WireUpBesideAPretendPi(camera, time)
        };

        var result = await _scene.RunAsync<StagedCameraRig>(token =>
            Around.Rig!.Camera.CaptureAsync(PictureRequest.Usual, token));

        Assert.That(result.Output, Does.Contain("2026-12-22T18:30:00.0000000Z camera_module sensor_time_missing"));
    }

    /// <summary>A sensor's time that the driver notes is written as the note's own is, in UTC with a Z.</summary>
    [Test]
    public async Task ANotedSensorTime_IsWrittenInUtc()
    {
        // The rig's clock starts in 2000, so this time is outside every call.
        var camera = new PretendCameraHardware();
        camera.SetSensorTime(new DateTimeOffset(2026, 12, 22, 18, 29, 59, TimeSpan.Zero));
        StagedCameraRig.Current = new Stage
        {
            Time = _scene.Clock,
            MakeDriver = (_, time) => WireUpBesideAPretendPi(camera, time)
        };

        var result = await _scene.RunAsync<StagedCameraRig>(token =>
            Around.Rig!.Camera.CaptureAsync(PictureRequest.Usual, token));

        Assert.That(result.Output,
            Does.Contain("sensor_time_outside_call").And.Contain("2026-12-22T18:29:59.0000000Z"));
    }

    /// <summary>
    /// Both contracts hold on a rig like the real one, its driver and its adapter over children that each give a still.
    /// Every child is let go.
    /// </summary>
    [TestCaseSource(typeof(CameraContract), nameof(CameraContract.Cases))]
    [TestCaseSource(typeof(FixedCameraContract), nameof(FixedCameraContract.Cases))]
    public async Task TheContracts_HoldOverAScriptedCamera(Func<ICameraRig, Task> check)
    {
        StagedCameraRig.Current = new Stage { Time = TimeProvider.System };

        await AssertItEndsAsync(_scene.Case.RunAsync<StagedCameraRig>((rig, _) => check(rig)), "the case ends");

        Assert.That(Around.Children.Select(child => child.IsLetGo), Is.Not.Empty.And.All.True);
        AssertTheHardwareIsLetGo();
    }

    /// <summary>
    /// With no bench run started, a case of the bench's own fixture is Ignored before anything is built or started.
    /// </summary>
    [Test]
    public async Task BehindAShutGate_ABenchCaseBuildsNothing()
    {
        if (BenchGate.ForTheRun.IsOpenFor(BenchPart.Camera, out _)) Assert.Ignore("This is a bench run.");
        bool isChecked = false;
        var fixture = new BenchCameraContractTests<StagedCameraRig>();

        Exception? ending = null;
        try
        {
            await AssertItEndsAsync(fixture.Holds(_ => Task.FromResult(isChecked = true)), "the case ends");
        }
        catch (ResultStateException word)
        {
            ending = word;
        }

        Assert.That((isChecked, Around.DriversBuilt, Around.Children.Count), Is.EqualTo((false, 0, 0)));
        Assert.That(ending, Is.InstanceOf<IgnoreException>());
    }

    /// <summary>
    /// Each of the thirteen cases has a name of its own that says its rig, and that the run's file takes.
    /// </summary>
    [Test]
    public void EachBenchCase_HasANameOfItsOwn()
    {
        var suite = new DefaultSuiteBuilder().BuildFrom(new TypeWrapper(typeof(BenchCameraContractTests<>)));
        string[] names = [.. CasesIn(suite).Select(test => test.FullName.Replace(',', ';'))];

        Assert.Multiple(() =>
        {
            Assert.That(names, Has.Length.EqualTo(13).And.Unique);
            Assert.That(names, Has.All.Contains(nameof(BenchCameraRig)));
            foreach (string name in names)
                Assert.That(new MeasurementRow(name, 0, default, "check", "ms").WriteAsLine, Throws.Nothing);
        });
    }

    /// <summary>A rig over this driver, which has no hardware.</summary>
    private StagedCameraRig RigOver(ScriptedCamera driver)
    {
        StagedCameraRig.Current = new Stage
        {
            Time = _scene.Clock,
            MakeDriver = (_, _) => DriverRoles.Of(driver)
        };
        return new StagedCameraRig();
    }

    /// <summary>Lets the time of this still pass, by its place in the order they are started in, from 1.</summary>
    private async Task LetTheStillsTimePassAsync(int still)
    {
        // Every still has the same time, so the ones before it are taken notice of first, or theirs would pass instead.
        for (int before = 1; before < still; before++)
            await _scene.Clock.UntilWaitedForAsync(StillTime).ConfigureAwait(false);
        await _scene.Clock.LetPassAsync(StillTime).ConfigureAwait(false);
    }

    /// <summary>Starts a case that takes one picture, and keeps the camera's own failure if it can't.</summary>
    private Task<BenchCaseScene.Result> StartACapture() => _scene.StartAsync<StagedCameraRig>(async _ =>
    {
        try
        {
            await CameraContract.ACapture_AnswersInTime_WithAWholeJpeg(Around.Rig!).ConfigureAwait(false);
        }
        catch (PartFailedException failure)
        {
            _checksFailure = failure;
            throw;
        }
    });

    /// <summary>Holds that the last rig's hardware takes no still any more, since its rig let it go.</summary>
    private static void AssertTheHardwareIsLetGo() =>
        Assert.That(() => Around.Hardware!.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None),
            Throws.InstanceOf<ObjectDisposedException>());

    /// <summary>Every case below this test, as NUnit would run them.</summary>
    private static IEnumerable<ITest> CasesIn(ITest test) =>
        test.HasChildren ? test.Tests.SelectMany(CasesIn) : [test];

    /// <summary>Waits for work that should end, and fails by its name when it doesn't.</summary>
    private static async Task AssertItEndsAsync(Task work, string what)
    {
        await Task.WhenAny(work, Task.Delay(WaitedClock.Patience)).ConfigureAwait(false);

        Assert.That(work.IsCompleted, $"in time, {what}");
        await work.ConfigureAwait(false);
    }
}

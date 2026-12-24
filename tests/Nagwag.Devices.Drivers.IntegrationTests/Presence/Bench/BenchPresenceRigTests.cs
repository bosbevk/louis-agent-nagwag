using System.Reflection;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Testing.Presence;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Drivers.IntegrationTests.Bench;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Cases;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Measurements;
using Nagwag.Devices.Drivers.Presence.Radar.Reports;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Wiring;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Builders;
using static Nagwag.Devices.Drivers.IntegrationTests.Presence.Bench.BenchPresenceRig;

namespace Nagwag.Devices.Drivers.IntegrationTests.Presence.Bench;

/// <summary>
/// The bench's presence rigs are wired as the device service is, give every wait an end, and leave no pin or port open
/// however a case goes. All of it is tried on pretend lines and a pretend radar.
/// </summary>
[Category("Integration")]
public sealed class BenchPresenceRigTests
{
    private const int Other = 202;

    /// <summary>The shortest time a timer can tell apart.</summary>
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(1);

    /// <summary>A short real wait, in which something that nothing held would have ended.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>How often a rig looks whether its radar is heard yet.</summary>
    private static readonly TimeSpan Look = TimeSpan.FromMilliseconds(100);

    /// <summary>Everything a check can ask of a presence sensor, and how long each may take.</summary>
    private static readonly Dictionary<string, (TimeSpan Deadline, Func<IPresenceSensor, Task> Ask)> Calls = new()
    {
        [nameof(IPresenceSensor.ReadAsync)] =
            (TimeSpan.FromSeconds(1), sensor => sensor.ReadAsync(CancellationToken.None)),
        [nameof(IPresenceSensor.CheckHealthAsync)] =
            (TimeSpan.FromSeconds(5), sensor => sensor.CheckHealthAsync(CancellationToken.None)),
        [nameof(IPresenceSensor.RadarReachMetres)] =
            (TimeSpan.FromSeconds(1), sensor => Task.Run(() => sensor.RadarReachMetres))
    };

    private BenchCaseScene _scene = null!;
    private WaitedClock _clock = null!;
    private PretendRadarPort _port = null!;

    /// <summary>What a call that hangs waits for, deaf to its token.</summary>
    private TaskCompletionSource _held = null!;

    /// <summary>The names of everything a check can ask, each a case of its own.</summary>
    private static IEnumerable<string> CallNames => Calls.Keys;

    /// <summary>Every rig the bench runs the contract on.</summary>
    private static Type[] BenchRigs =>
    [
        .. typeof(BenchPresenceSensorContractTests<>).GetCustomAttributes<TestFixtureAttribute>()
            .Select(fixture => fixture.Arguments[0]).OfType<Type>()
    ];

    /// <summary>What stands around the rig built last, or the next one.</summary>
    private static StagedPresenceRig.Stage Stage => StagedPresenceRig.Current;

    /// <summary>A rig whose radar nobody hears, over a driver that does all it is asked, and free nodes.</summary>
    [SetUp]
    public void SetTheScene()
    {
        _scene = new BenchCaseScene();
        _scene.Planted.Write("dev/serial0", "");
        _clock = new WaitedClock();
        _port = new PretendRadarPort();
        _held = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        StagedPresenceRig.Current = new StagedPresenceRig.Stage { Time = _clock };
    }

    /// <summary>Lets go of whatever still hangs.</summary>
    [TearDown]
    public void ClearTheScene()
    {
        _held.TrySetResult();
        _scene.Dispose();
    }

    /// <summary>The driver gets the pins and the port of the service's own settings, each for its own sensor.</summary>
    [Test]
    public async Task TheBenchPresenceRig_TakesTheServicesWiringDefaults()
    {
        var wiring = new PresenceWiringOptions();
        List<string> ports = [];
        using var lines = new PretendSensorLines();
        lines.Line(wiring.HeatSensorPin).Set(high: true);

        var driver = WireUp(lines, name =>
        {
            ports.Add(name);
            return _port;
        }, new OutputJournal(TestContext.Out, TimeProvider.System), TimeProvider.System);
        await driver.QualifyAsync(CancellationToken.None);
        var reading = await driver.ReadAsync(CancellationToken.None);
        await AssertItEndsAsync(driver.StopAsync(CancellationToken.None), "the driver stops");

        Assert.Multiple(() =>
        {
            Assert.That(lines.Taken, Is.EquivalentTo(new[] { wiring.HeatSensorPin, wiring.RadarOutPin }));
            Assert.That(ports, Is.EqualTo(new[] { wiring.RadarPortName }));
            Assert.That((reading.Heat.Detected, reading.Radar.Detected), Is.EqualTo((true, false)), "heat, radar");
        });
    }

    /// <summary>A reading and a look at the health may take as long as the service allows them.</summary>
    [Test]
    public void TheBenchPresenceRig_TakesTheServicesDeadlines() =>
        Assert.That((BenchPresenceRig.ReadDeadline, BenchPresenceRig.CheckDeadline),
            Is.EqualTo((new PresenceOptions().ReadDeadline, new HealthOptions().CheckDeadline)));

    /// <summary>
    /// Every rig the contract runs on is the presence sensors', and may take as long to start and to stop as the
    /// service allows. A whole check gets 15 seconds, and whoever moves a deadline of the service looks at that again.
    /// </summary>
    [Test]
    public void EveryBenchPresenceRig_TakesTheServicesDeadlines()
    {
        var expected = (BenchPart.Presence, new QualificationOptions().Deadline, TimeSpan.FromSeconds(15),
            new OrderlyStopOptions().Deadline);

        Assert.Multiple(() =>
        {
            Assert.That(BenchRigs,
                Is.SupersetOf(new[]
                {
                    typeof(BenchEmptyRoomRig), typeof(BenchSomeoneThereRig), typeof(BenchUnheardRadarRig)
                }));
            foreach (var rig in BenchRigs) Assert.That(SaidByTheType(rig), Is.EqualTo(expected), rig.Name);
        });
    }

    /// <summary>
    /// A rig over the board's own pins and port can be built and stopped on a machine that has neither, since nothing
    /// is opened before it proves its hardware.
    /// </summary>
    [TestCase(true, TypeArgs = [typeof(BenchEmptyRoomRig)])]
    [TestCase(true, TypeArgs = [typeof(BenchSomeoneThereRig)])]
    [TestCase(false, TypeArgs = [typeof(BenchUnheardRadarRig)])]
    public async Task ARealRigThatWasOnlyBuilt_CanBeStopped<TRig>(bool isHeard) where TRig : BenchPresenceRig, new()
    {
        var rig = new TRig();

        await AssertItEndsAsync(rig.StopAsync(CancellationToken.None), "the rig stops");

        Assert.That((rig.RadarIsHeard, rig.HasCallsRunning), Is.EqualTo((isHeard, false)));
    }

    /// <summary>Building a rig reads no pin and opens no port, and its stop still lets the lines go.</summary>
    [Test]
    public async Task ARigThatWasOnlyBuilt_HasOpenedNothing()
    {
        StagedPresenceRig.Current = StageOverPretendSensors();
        var wiring = new PresenceWiringOptions();
        var rig = new StagedPresenceRig();

        await AssertItEndsAsync(rig.StopAsync(CancellationToken.None), "the rig stops");

        Assert.That(
            (Stage.Lines.Line(wiring.HeatSensorPin).Reads, Stage.Lines.Line(wiring.RadarOutPin).Reads, _port.Tries,
                Stage.Lines.Disposals), Is.EqualTo((0, 0, 0, 1)));
    }

    /// <summary>Nobody can stop a rig that broke while it was built, so it lets the lines go itself.</summary>
    [Test]
    public void ARigThatBreaksWhileBuilt_LetsTheLinesGo()
    {
        var failure = new IOException("no driver");
        StagedPresenceRig.Current = new StagedPresenceRig.Stage { MakeDriver = (_, _, _) => throw failure };

        Assert.That(() => new StagedPresenceRig(), Throws.Exception.SameAs(failure));

        Assert.That(Stage.Lines.Disposals, Is.EqualTo(1));
    }

    /// <summary>A rig with a radar to hear is ready only once that radar is ok, which it asks every 100 ms.</summary>
    [Test]
    public async Task ABenchPresenceRig_WaitsUntilItsHeardRadarIsOk()
    {
        SetAHeardRadar(check => check < 3 ? PartReason.NoResponse : null);
        var qualifying = new StagedPresenceRig().QualifyAsync(CancellationToken.None);

        await _clock.LetPassAsync(Look);
        await _clock.UntilWaitedForAsync(Look);
        Assert.That((qualifying.IsCompleted, Stage.Driver.Checks), Is.EqualTo((false, 2)));

        _clock.Advance(Look);
        await AssertItEndsAsync(qualifying, "the rig is ready");
        Assert.That(Stage.Driver.Checks, Is.EqualTo(3));
    }

    /// <summary>A radar that isn't ok in 5 seconds fails the rig, with the radar's name and its last reason.</summary>
    [Test]
    public async Task ARadarThatNeverComesUp_FailsTheRigAfterFiveSeconds()
    {
        SetAHeardRadar(check => check < 40 ? PartReason.NoResponse : PartReason.BadReadings);
        var qualifying = new StagedPresenceRig().QualifyAsync(CancellationToken.None);

        for (int look = 1; look < 50; look++) await _clock.LetPassAsync(Look);
        await _clock.UntilWaitedForAsync(Look);
        Assert.That(qualifying.IsCompleted, Is.False, "after 4.9 s");

        _clock.Advance(Look);
        await AssertItEndsAsync(Task.WhenAny(qualifying), "the rig gives up");
        Assert.That(qualifying.Exception?.InnerException?.Message,
            Does.Contain("radar").And.Contain("bad_readings").And.Not.Contain("no_response"));
    }

    /// <summary>A rig told to give up while it waits for its radar stops waiting.</summary>
    [Test]
    public async Task ARigGivenUpWhileItWaitsForItsRadar_StopsWaiting()
    {
        SetAHeardRadar(_ => PartReason.NoResponse);
        using var caller = new CancellationTokenSource();
        var qualifying = new StagedPresenceRig().QualifyAsync(caller.Token);
        await _clock.UntilWaitedForAsync(Look);

        await caller.CancelAsync();

        await AssertItEndsAsync(Task.WhenAny(qualifying), "the wait ends");
        Assert.That(qualifying.IsCanceled);
    }

    /// <summary>A rig whose radar nobody can hear is ready as soon as its driver is.</summary>
    [Test]
    public async Task ARigWithAnUnheardRadar_DoesntWaitForIt()
    {
        bool hasProved = false;
        Stage.Driver.RadarReason = _ => PartReason.NoResponse;
        Stage.Driver.Qualify = _ =>
        {
            hasProved = true;
            return Task.CompletedTask;
        };

        await AssertItEndsAsync(new StagedPresenceRig().QualifyAsync(CancellationToken.None), "the rig is ready");

        Assert.That((hasProved, Stage.Driver.Checks), Is.EqualTo((true, 0)));
    }

    /// <summary>The lines are kept until the driver has really stopped, since its loops still read them.</summary>
    [Test]
    public async Task TheBenchPresenceRig_StopsTheDriverAndWaits()
    {
        Stage.Driver.Stop = _ => _held.Task;
        var stopping = new StagedPresenceRig().StopAsync(CancellationToken.None);

        await Task.WhenAny(stopping, Task.Delay(Moment));
        Assert.That((stopping.IsCompleted, Stage.Driver.Stops, Stage.Lines.Disposals), Is.EqualTo((false, 1, 0)));

        _held.SetResult();
        await AssertItEndsAsync(stopping, "the rig stops");
        Assert.That(Stage.Lines.Disposals, Is.EqualTo(1));
    }

    /// <summary>A driver that can't stop doesn't keep the lines, and its own failure still comes through.</summary>
    [Test]
    public async Task ADriverThatCantStop_StillLosesTheLines()
    {
        var failure = new IOException("the port won't close");
        Stage.Driver.Stop = _ => throw failure;
        var stopping = new StagedPresenceRig().StopAsync(CancellationToken.None);

        await AssertItEndsAsync(Task.WhenAny(stopping), "the rig's stop ends");

        Assert.That((stopping.Exception?.InnerException, Stage.Lines.Disposals), Is.EqualTo((failure, 1)));
    }

    /// <summary>Neither does one that is deaf to the end of its time.</summary>
    [Test]
    public async Task ADriverDeafToTheStopsEnd_StillLosesTheLines()
    {
        using var deadline = new CancellationTokenSource();
        Stage.Driver.Stop = _ => _held.Task;
        var stopping = new StagedPresenceRig().StopAsync(deadline.Token);

        await deadline.CancelAsync();
        await AssertItEndsAsync(Task.WhenAny(stopping), "the rig's stop ends");

        Assert.That((stopping.IsCanceled, Stage.Lines.Disposals), Is.EqualTo((true, 1)));
    }

    /// <summary>
    /// Whatever a check asks, it is let go at that call's own deadline, and the rig says that the call still runs until
    /// it has ended.
    /// </summary>
    [TestCaseSource(nameof(CallNames))]
    public async Task TheBoundedRoles_PassEveryCallThroughTheBound(string name)
    {
        var (deadline, ask) = Calls[name];
        Stage.Driver.Hold = () => _held.Task;
        var rig = new StagedPresenceRig();
        var asked = ask(rig.Sensor);
        await _clock.UntilWaitedForAsync(deadline);

        _clock.Advance(deadline - Tick);
        await Task.WhenAny(asked, Task.Delay(Moment));
        Assert.That((asked.IsCompleted, rig.HasCallsRunning), Is.EqualTo((false, true)), "a tick before");

        _clock.Advance(Tick);
        await AssertItEndsAsync(Task.WhenAny(asked), "the caller is let go");
        Assert.That(asked.Exception?.InnerException, Is.InstanceOf<TimeoutException>());
        Assert.That(rig.HasCallsRunning, "the call still runs");

        _held.SetResult();
        Assert.That(() => rig.HasCallsRunning, Is.False.After(5000, 5), "the call has ended");
    }

    /// <summary>The calls tried above are all there are, so a new member of the sensor asks for its deadline.</summary>
    [Test]
    public void EverythingASensorCanBeAsked_IsTried()
    {
        var members = typeof(IPresenceSensor).GetInterfaces().Append(typeof(IPresenceSensor))
            .SelectMany(role => role.GetMembers(BindingFlags.Public | BindingFlags.Instance))
            .Where(member => member is not MethodInfo { IsSpecialName: true });

        Assert.That(CallNames, Is.EquivalentTo(members.Select(member => member.Name)));
    }

    /// <summary>
    /// The rig names the board's two pin files and the port of the service's settings, all in the folder it is given.
    /// </summary>
    [Test]
    public void TheBenchPresenceRig_HandsTheReaderTheWiringsNodes()
    {
        string port = Path.GetFileName(new PresenceWiringOptions().RadarPortName);

        var nodes = BenchPresenceRig.Nodes("root");

        string[] names = ["gpiomem", "gpiochip0", port];
        Assert.That(nodes, Is.EqualTo(names.Select(name => Path.Combine("root", name))));
    }

    /// <summary>While somebody else has any of the nodes, no driver is built and no line is taken.</summary>
    [TestCase("gpiomem")]
    [TestCase("gpiochip0")]
    [TestCase("serial0")]
    public async Task ANodeSomebodyHas_KeepsTheDriverFromBeingBuilt(string node)
    {
        string path = _scene.Planted.PathOf($"dev/{node}");
        _scene.Planted.WriteProcess(Other, "python3", mapped: [path]);

        var result = await _scene.RunAsync<StagedPresenceRig>();

        Assert.That((result.Status, Stage.DriversBuilt), Is.EqualTo((TestStatus.Inconclusive, 0)));
        Assert.That(result.Message, Does.Contain($"pid {Other}").And.Contain(path));
    }

    /// <summary>The port's name is a link, and whoever has the file behind it has the port.</summary>
    [Test]
    [Platform("Linux", Reason = "It needs a symbolic link, which Windows lets only an administrator make.")]
    public async Task WhoeverHasTheFileBehindThePort_KeepsTheDriverFromBeingBuilt()
    {
        string behind = _scene.Planted.PathOf("dev/ttyAMA0");
        _scene.Planted.Write("dev/ttyAMA0", "");
        File.Delete(_scene.Planted.PathOf("dev/serial0"));
        _scene.Planted.Link("dev/serial0", behind);
        _scene.Planted.WriteProcess(Other, "python3");
        _scene.Planted.Open(Other, 3, behind);

        var result = await _scene.RunAsync<StagedPresenceRig>();

        Assert.That((result.Status, Stage.DriversBuilt), Is.EqualTo((TestStatus.Inconclusive, 0)));
    }

    /// <summary>
    /// The contract holds on a rig like the real ones, its driver over pretend lines and a pretend radar. The case
    /// leaves the port closed and the lines let go.
    /// </summary>
    [TestCaseSource(typeof(PresenceSensorContract), nameof(PresenceSensorContract.Cases))]
    public async Task TheContract_HoldsOverPretendSensors(Func<IPresenceRig, Task> check)
    {
        StagedPresenceRig.Current = StageOverPretendSensors();
        var sending = SendFramesAsync();

        await AssertItEndsAsync(_scene.Case.RunAsync<StagedPresenceRig>((rig, _) => check(rig)), "the case ends");
        await AssertItEndsAsync(sending, "the port is closed");

        Assert.That(Stage.Lines.Disposals, Is.EqualTo(1));
    }

    /// <summary>
    /// A case whose radar never came up is Failed with no check, and its lines and its port are let go all the same.
    /// What the driver noted on the way is in the case's output.
    /// </summary>
    [Test]
    public async Task ACaseWhoseRadarNeverComesUp_LeavesNothingOpen()
    {
        _port.FailNextOpen();
        StagedPresenceRig.Current = StageOverPretendSensors();
        bool isChecked = false;

        var result = await _scene.RunAsync<StagedPresenceRig>(_ =>
        {
            isChecked = true;
            return Task.CompletedTask;
        });

        result.AssertFailedSaying("the qualification of StagedPresenceRig failed", "radar", "no_response");
        Assert.That(result.Output, Does.Contain("radar_link_lost"));
        Assert.That((isChecked, Stage.Lines.Disposals), Is.EqualTo((false, 1)));
        Assert.That((await _port.OpenedAsync(1)).IsDisposed, "the port is closed");
    }

    /// <summary>What the driver notes carries the time on the rig's own clock, in UTC.</summary>
    [Test]
    public async Task WhatTheDriverNotes_CarriesTheRigsTime()
    {
        _clock.SetUtcNow(new DateTimeOffset(2026, 12, 22, 18, 30, 0, TimeSpan.Zero));
        StagedPresenceRig.Current = new StagedPresenceRig.Stage
        {
            Time = _clock,
            MakeDriver = (lines, journal, time) => DriverRoles.Of(WireUp(lines, _ => _port, journal, time))
        };
        Stage.Lines.Line(new PresenceWiringOptions().HeatSensorPin).FailReads();

        var result = await _scene.RunAsync<StagedPresenceRig>();

        Assert.That(result.Output,
            Does.Contain("2026-12-22T18:30:00.0000000Z heat_sensor heat_sensor_line_unreadable"));
    }

    /// <summary>
    /// With no bench run started, a case of the bench's own fixture is Ignored before anything is built or a line is
    /// taken.
    /// </summary>
    [Test]
    public async Task BehindAShutGate_ABenchCaseBuildsNothing()
    {
        if (BenchGate.ForTheRun.IsOpenFor(BenchPart.Presence, out _)) Assert.Ignore("This is a bench run.");
        bool isChecked = false;
        var fixture = new BenchPresenceSensorContractTests<StagedPresenceRig>();

        Exception? ending = null;
        try
        {
            await AssertItEndsAsync(fixture.Holds(_ => Task.FromResult(isChecked = true)), "the case ends");
        }
        catch (ResultStateException word)
        {
            ending = word;
        }

        Assert.That((isChecked, Stage.DriversBuilt, Stage.Lines.Taken.Count), Is.EqualTo((false, 0, 0)));
        Assert.That(ending, Is.InstanceOf<IgnoreException>());
    }

    /// <summary>
    /// Each case has a name of its own that says its scene, which a filter can pick the scene by and the run's file
    /// takes.
    /// </summary>
    [Test]
    public void EachBenchCase_HasANameOfItsOwn()
    {
        var suite = new DefaultSuiteBuilder().BuildFrom(new TypeWrapper(typeof(BenchPresenceSensorContractTests<>)));
        string[] names = [.. CasesIn(suite).Select(test => test.FullName.Replace(',', ';'))];

        Assert.Multiple(() =>
        {
            Assert.That(names, Is.Unique);
            foreach (var rig in BenchRigs)
                Assert.That(names.Count(name => name.Contains(rig.Name)), Is.EqualTo(8), rig.Name);
            foreach (string name in names)
                Assert.That(new MeasurementRow(name, 0, default, "check", "ms").WriteAsLine, Throws.Nothing);
        });
    }

    /// <summary>The program whose memory a run follows is the one the service is built as.</summary>
    [Test]
    public void TheWatchedServiceName_IsTheServicesAssemblyName() =>
        Assert.That(typeof(PresenceWiringOptions).Assembly.GetName().Name, Is.EqualTo(BenchRun.ServiceProgram));

    /// <summary>Has the next rig's radar be one to hear, not ok for this reason at each check.</summary>
    private void SetAHeardRadar(Func<int, PartReason?> reason)
    {
        StagedPresenceRig.Current = new StagedPresenceRig.Stage
        {
            RadarIsHeard = true,
            Time = _clock
        };
        Stage.Driver.RadarReason = reason;
    }

    /// <summary>
    /// A stage with the driver the real rigs have, over pretend lines and the pretend radar, on the real clock. Someone
    /// is there, and the radar's line says so.
    /// </summary>
    private StagedPresenceRig.Stage StageOverPretendSensors()
    {
        var stage = new StagedPresenceRig.Stage
        {
            RadarIsHeard = true,
            Time = TimeProvider.System,
            MakeDriver = (lines, journal, time) => DriverRoles.Of(WireUp(lines, _ => _port, journal, time))
        };
        stage.Lines.Line(new PresenceWiringOptions().RadarOutPin).Set(high: true);
        return stage;
    }

    /// <summary>Has the pretend radar tell of someone, again and again until its port is closed.</summary>
    private async Task SendFramesAsync()
    {
        byte[] someone = PretendRadarFrames.Of(new RadarReport(RadarTargetState.Moving, 150, 60, 150, 60, 150));
        var link = await _port.OpenedAsync(1).ConfigureAwait(false);
        while (!link.IsDisposed)
        {
            link.Send(someone);
            await Task.Delay(TimeSpan.FromMilliseconds(20)).ConfigureAwait(false);
        }
    }

    /// <summary>What a rig's type says of itself: its part, and its three deadlines in the order of a case.</summary>
    private static object? SaidByTheType(Type rig) =>
        typeof(BenchPresenceRigTests).GetMethod(nameof(SaidBy), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(rig).Invoke(null, null);

    /// <summary>The same, for a rig whose type is known.</summary>
    private static (BenchPart, TimeSpan, TimeSpan, TimeSpan) SaidBy<TRig>() where TRig : IBenchRig =>
        (TRig.Part, TRig.QualifyDeadline, TRig.WholeCheckDeadline, TRig.StopDeadline);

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

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Health.TimedOut;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Tests.Health.Fakes;

namespace Nagwag.Devices.Service.Tests.Hosting.Qualification;

/// <summary>
/// The start's qualification: each driver side by side through the part calls, within the deadline on the device's
/// clock; one that misses it walked away from, its part held as timed out, and its attempt kept until it ends; and one
/// that breaks left out, its part held too. The camera, which a trial brings back, is held never:
/// <see cref="LateAndBrokenStartTests"/> has it.
/// </summary>
public sealed class StartupQualificationTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>How long a test waits, in real time, for what happens off its own thread.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>A short real wait, in which what has already been decided comes to its end.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(150);

    private FakeTimeProvider _time = null!;
    private FrameStore _frames = null!;
    private HealthRegister _register = null!;
    private RecordingLogger<StartupQualification> _log = null!;
    private HeldLights? _hung;

    /// <summary>A fresh clock, register and log for each test.</summary>
    [SetUp]
    public void SetUp()
    {
        _time = new FakeTimeProvider();
        _frames = new FrameStore(FrameLimits.Default, _time);
        _log = new RecordingLogger<StartupQualification>();
    }

    /// <summary>The frame store's timer goes with it, and lights a test left hung are let go.</summary>
    [TearDown]
    public void TearDown()
    {
        _hung?.Release();
        _hung = null;
        _frames.Dispose();
    }

    /// <summary>
    /// A driver that hangs is walked away from at the deadline, whether or not it honours its token: its part is held
    /// as driver_timed_out, its token cancelled, and the start goes on with no wait past the deadline.
    /// </summary>
    [Test]
    public async Task AtTheDeadline_AHungDriverIsHeld_AndTheStartGoesOn()
    {
        var lights = new HeldLights();
        var qualification = QualificationOf(lights);

        var running = qualification.RunAsync(CancellationToken.None);
        await UntilAsync(() => lights.Asked.Count == 1, "The lights' qualification");
        _time.Advance(Deadline - TimeSpan.FromMilliseconds(1));
        var stillWaiting = !running.IsCompleted;
        _time.Advance(TimeSpan.FromMilliseconds(1));
        await running.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(stillWaiting, Is.True);
            Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.DriverTimedOut));
            Assert.That(lights.QualificationToken.IsCancellationRequested, Is.True);
            Assert.That(_log.Lines, Has.Count.EqualTo(1));
            Assert.That(_log.Lines[0].Level, Is.EqualTo(LogLevel.Warning));
        });
    }

    /// <summary>Released late, the attempt changes no health, and its end is logged once.</summary>
    [Test]
    public async Task ReleasedLate_ChangesNoHealth_AndItsEndIsLogged()
    {
        var lights = new HeldLights();
        var qualification = QualificationOf(lights);
        var running = qualification.RunAsync(CancellationToken.None);
        _time.Advance(Deadline);
        await running.WaitAsync(TimeSpan.FromSeconds(5));

        lights.Release();
        await qualification.AbandonedEndedAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.DriverTimedOut));
            Assert.That(_log.Lines, Has.Count.EqualTo(2));
        });
    }

    /// <summary>
    /// A driver that still qualifies past its deadline may be running its own work, so the stop is owed to it, though
    /// its part stays held.
    /// </summary>
    [Test]
    public async Task QualifiedLate_IsStillOwedItsStop()
    {
        var lights = new HeldLights();
        var qualification = QualificationOf(lights);
        var running = qualification.RunAsync(CancellationToken.None);
        _time.Advance(Deadline);
        await running.WaitAsync(TimeSpan.FromSeconds(5));
        var owedBefore = qualification.HasQualified(lights);

        lights.Release();
        await qualification.AbandonedEndedAsync().WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Multiple(() =>
        {
            Assert.That(owedBefore, Is.False);
            Assert.That(qualification.HasQualified(lights), Is.True);
            Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.DriverTimedOut));
        });
    }

    /// <summary>One driver's hang doesn't delay another's qualification: they run side by side.</summary>
    [Test]
    public async Task OneDriversHang_DoesntDelayAnothers()
    {
        _hung = new HeldLights();
        var quick = new HeldLights(held: false);
        var qualification = QualificationOf(_hung, quick);

        _ = qualification.RunAsync(CancellationToken.None);
        await UntilAsync(() => qualification.HasQualified(quick), "The quick driver's qualification");

        Assert.That(quick.Asked, Is.EqualTo(new[] { "qualify", "qualified" }));
    }

    /// <summary>
    /// A driver that blocks the thread that called it holds neither another driver nor the start: the other
    /// qualifies, and at the deadline the blocked one is held as timed out and the start goes on.
    /// </summary>
    [Test]
    public async Task ADriverThatBlocksItsThread_HoldsNeitherAnotherNorTheStart()
    {
        _hung = new HeldLights { BlocksItsThread = true };
        var quick = new HeldLights(held: false);
        var qualification = QualificationOf(_hung, quick);

        var running = Task.Run(() => qualification.RunAsync(CancellationToken.None));
        await UntilAsync(() => qualification.HasQualified(quick), "The quick driver's qualification");
        _time.Advance(Deadline);
        await running.WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(quick.Asked, Is.EqualTo(new[] { "qualify", "qualified" }));
            Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.DriverTimedOut));
            Assert.That(qualification.HasQualified(_hung), Is.False);
        });
    }

    /// <summary>A fault a driver throws in qualification marks its part down, as every call's does.</summary>
    [Test]
    public async Task AFaultInQualification_MarksItsPartDown()
    {
        var fault = new PartFailedException(DevicePart.InfraredLights, PartReason.HardwareFault);
        var lights = new HeldLights(held: false) { Fault = fault };

        await QualificationOf(lights).RunAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.HardwareFault));
    }

    /// <summary>
    /// A driver whose proof breaks with no part at fault is left out alone, a timeout or a cancellation of its own too:
    /// one line, the other driver qualified, and its part held down though a check of it would answer ok.
    /// </summary>
    [TestCase(typeof(InvalidOperationException))]
    [TestCase(typeof(TimeoutException))]
    [TestCase(typeof(OperationCanceledException))]
    public async Task AProofThatBreaks_LeavesOutItsPartsAlone(Type kind)
    {
        var broke = (Exception)Activator.CreateInstance(kind, "nobody foresaw this")!;
        var lights = new HeldLights(held: false) { Fault = broke };
        var other = new HeldLights(held: false);
        var qualification = QualificationOf(lights, other);

        await qualification.RunAsync(CancellationToken.None).WaitAsync(Patience);
        await _register.RefreshAsync(CancellationToken.None);

        var why = $"infrared_lights broke with no part at fault: {kind.Name}: nobody foresaw this";
        var words = $"""
            The qualification of {why}. They are unavailable, and the start goes on
            without them.
            """;
        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(DevicePart.InfraredLights), Is.EqualTo(
                new PartHealth(DevicePart.InfraredLights, PartCondition.Unavailable, PartReason.NoResponse)));
            Assert.That(_log.Lines, Is.EqualTo(new[] { (LogLevel.Warning, words) }));
            Assert.That(qualification.HasQualified(other), Is.True);
            Assert.That(qualification.HasQualified(lights), Is.False);
        });
    }

    /// <summary>
    /// The start isn't over once one driver has broken: it waits for the other until that one's deadline, and no
    /// longer.
    /// </summary>
    [Test]
    public async Task AProofThatBreaks_DoesntEndTheWaitForAnother()
    {
        _hung = new HeldLights();
        var breaking = new HeldLights(held: false) { Fault = new InvalidOperationException() };
        var running = QualificationOf(_hung, breaking).RunAsync(CancellationToken.None);
        await UntilAsync(() => _log.Lines.Count == 1, "The broken driver's line");

        _time.Advance(Deadline - TimeSpan.FromTicks(1));
        await Task.Delay(Moment);
        var stillWaiting = !running.IsCompleted;
        _time.Advance(TimeSpan.FromTicks(1));
        await running.WaitAsync(Patience);

        Assert.That(stillWaiting, Is.True);
        Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.DriverTimedOut));
    }

    /// <summary>
    /// A proof that ends in the very moment its deadline passes, before the start has looked, is late and not broken:
    /// its part is held as timed out, and its stop is owed.
    /// </summary>
    [Test]
    public async Task AProofThatEndsAsItsDeadlinePasses_IsLate()
    {
        var lights = new HeldLights();
        var qualification = QualificationOf(lights);
        var looks = new HeldLooks();
        var running = looks.Begin(() => qualification.RunAsync(CancellationToken.None));
        await UntilAsync(() => lights.Asked.Count == 1, "The lights' qualification");
        _time.Advance(Deadline);
        await UntilAsync(() => looks.Held == 1, "The start's look at the missed deadline");

        lights.Release();
        await UntilAsync(() => lights.Asked.Count == 2, "The late proof");
        await Task.Delay(Moment);
        looks.LetGo();
        await running.WaitAsync(Patience);
        await qualification.AbandonedEndedAsync().WaitAsync(Patience);

        Assert.Multiple(() =>
        {
            Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.DriverTimedOut));
            Assert.That(qualification.HasQualified(lights), Is.True);
            Assert.That(_log.Lines, Has.Count.EqualTo(2), "that it was late, and how it ended");
        });
    }

    /// <summary>
    /// A stop that comes as a proof breaks ends the start with what the driver threw. Nothing is marked down and
    /// nothing is logged, since the stop is never taken for a broken proof.
    /// </summary>
    [Test]
    public async Task AStopAsAProofBreaks_EndsTheStart_AndLeavesNothingOut()
    {
        var broke = new IOException("cut off by the stop");
        var lights = new HeldLights { Fault = broke };
        var qualification = QualificationOf(lights);
        using var stop = new CancellationTokenSource();
        var looks = new HeldLooks();
        var running = looks.Begin(() => qualification.RunAsync(stop.Token));
        lights.Release();
        await UntilAsync(() => looks.Held == 1, "The start's look at the broken proof");

        await stop.CancelAsync();
        looks.LetGo();

        await Assert.ThatAsync(() => running.WaitAsync(Patience), Throws.Exception.SameAs(broke));
        Assert.That(_log.Lines, Is.Empty);
        Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.NotCheckedYet));
    }

    /// <summary>
    /// A driver that goes wrong as it is called off at its deadline, throwing or hanging there, is left out all the
    /// same, and the start goes on.
    /// </summary>
    [Test]
    public async Task ACallOffThatGoesWrong_DoesntHoldTheStart([Values] bool hangs)
    {
        using var letGo = new ManualResetEventSlim();
        var lights = new HeldLights
        {
            OnCallOff = hangs ? letGo.Wait : () => throw new InvalidOperationException("its own call-off")
        };
        var running = QualificationOf(lights).RunAsync(CancellationToken.None);
        await UntilAsync(() => lights.Asked.Count == 1, "The lights' qualification");

        try
        {
            _time.Advance(Deadline);
            await Assert.ThatAsync(() => running.WaitAsync(Patience), Throws.Nothing);
            Assert.That(HealthOf(DevicePart.InfraredLights).Reason, Is.EqualTo(PartReason.DriverTimedOut));
        }
        finally
        {
            letGo.Set();
            lights.Release();
        }
    }

    /// <summary>
    /// The start's qualification over these lights, the first for the infrared lights and a second, if given, for the
    /// speaker, each with its own place in the register.
    /// </summary>
    private StartupQualification QualificationOf(HeldLights lights, HeldLights? speaker = null)
    {
        HealthRegister.Source[] sources =
        [
            new(new PretendCamera(), [DevicePart.CameraModule, DevicePart.HeadPosition]),
            new(_frames, [DevicePart.FrameStore]),
            new(new PretendPresenceSensor(), [DevicePart.Radar, DevicePart.HeatSensor]),
            new(speaker is null ? new PretendSpeaker() : speaker, [DevicePart.Speaker]),
            new(lights, [DevicePart.InfraredLights])
        ];
        _register = new HealthRegister(DeviceProfile.Camera, sources, NullLogger<HealthRegister>.Instance);
        List<QualifyingDriver> drivers = [new(lights, [DevicePart.InfraredLights])];
        if (speaker is not null)
            drivers.Add(new QualifyingDriver(speaker, [DevicePart.Speaker]));
        var options = Options.Create(new QualificationOptions { Deadline = Deadline });
        var overdue = new OverdueCalls(_time, NullLogger<OverdueCalls>.Instance);
        var calls = new PartCalls(_register, overdue, camera: null);
        return new StartupQualification(drivers, calls, _register, options, _time, _log);
    }

    /// <summary>One part's health as the register holds it now.</summary>
    private PartHealth HealthOf(DevicePart part) => _register.Parts.Single(health => health.Part == part);

    /// <summary>Waits, in real time, until this holds, and fails naming what never came.</summary>
    private static async Task UntilAsync(Func<bool> holds, string what)
    {
        using var patience = new CancellationTokenSource(Patience);
        while (!holds())
        {
            if (patience.IsCancellationRequested)
                Assert.Fail($"{what} never came.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
        }
    }

    /// <summary>
    /// Holds the start back each time it would look at how a driver's proof ended, until the test lets it, so what
    /// happens in between is no race.
    /// </summary>
    private sealed class HeldLooks : SynchronizationContext
    {
        private readonly ConcurrentQueue<(SendOrPostCallback Look, object? State)> _held = [];

        /// <summary>How many looks are held now.</summary>
        public int Held => _held.Count;

        /// <summary>Begins this call with its looks held, and the test's own thread left as it was.</summary>
        public Task Begin(Func<Task> call)
        {
            var before = Current;
            SetSynchronizationContext(this);
            try
            {
                return call();
            }
            finally
            {
                SetSynchronizationContext(before);
            }
        }

        /// <summary>Lets every look held now go on.</summary>
        public void LetGo()
        {
            while (_held.TryDequeue(out var next))
                next.Look(next.State);
        }

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state) => _held.Enqueue((d, state));
    }
}

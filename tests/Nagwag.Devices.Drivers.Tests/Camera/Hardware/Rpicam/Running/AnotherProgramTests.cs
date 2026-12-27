using System.Diagnostics;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;
using ThreadState = System.Diagnostics.ThreadState;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// Somebody else's camera program is there as the device starts. One that holds no memory in two looks 5 seconds apart
/// can't end any more, and any other is using the camera. Nothing is started beside either.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class AnotherProgramTests
{
    /// <summary>The number of the look that comes when the first five seconds are over.</summary>
    private const int LastLook = 21;

    /// <summary>When the program in the way was started.</summary>
    private static readonly DateTime StartedAt = new(2026, 12, 22, 19, 0, 0, DateTimeKind.Utc);

    /// <summary>A program that holds no memory, and says nothing of its threads.</summary>
    private static readonly RunningProgram Empty = Program(memory: 0);

    private LookingCamera _camera = null!;
    private RecordingCameraJournal _journal = null!;
    private CameraDriver _driver = null!;

    /// <summary>A driver over a camera that has taken no still yet.</summary>
    [SetUp]
    public void MakeTheDriver()
    {
        _camera = new LookingCamera();
        _journal = new RecordingCameraJournal();
        var watch = QuietWatch.BuildOver(new CameraHeat(HeatLimits.Highest, _camera.Clock));
        _driver = new CameraDriver(_camera.Hardware, watch, _journal, _camera.Clock);
    }

    /// <summary>Lets the camera go.</summary>
    [TearDown]
    public void DisposeTheCamera() => _camera.Dispose();

    /// <summary>
    /// No memory in any look for five seconds is a program that can't end, so the camera can't be closed. Memory, or
    /// memory nobody can read, is a camera in use.
    /// </summary>
    [TestCase(0L, PartReason.CannotClose)]
    [TestCase(48_000_000L, PartReason.InUse)]
    [TestCase(null, PartReason.InUse)]
    public async Task AProgramThatStays_IsStuckOnlyWithoutMemory(long? memory, PartReason expected)
    {
        _camera.Answer = _ => Program(memory);

        await StartInVainAsync();

        Assert.That(await ModuleAsync(), Is.EqualTo(Down(expected)));
    }

    /// <summary>
    /// The same number and name with another start is another program, so neither was seen without memory for long.
    /// </summary>
    [Test]
    public async Task AnotherProgramWithTheSameNumber_IsNotTheStuckOne()
    {
        _camera.Answer = look => look < LastLook ? Empty : Program(memory: 0, StartedAt.AddSeconds(4));

        await StartInVainAsync();

        Assert.That(await ModuleAsync(), Is.EqualTo(Down(PartReason.InUse)));
    }

    /// <summary>
    /// A program whose memory is gone in one look and which has gone itself by the next held up nothing: the still
    /// comes.
    /// </summary>
    [Test]
    public async Task AProgramThatIsJustEnding_HoldsUpNothingForLong()
    {
        _camera.Answer = look => look < LastLook ? Empty : null;

        var starting = _driver.QualifyAsync(CancellationToken.None);
        await _camera.MoveOverLooksAsync(LastLook - 1);
        await _camera.SeeTheStillComeAsync(starting, starts: 1);

        Assert.That(await ModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// When the utility itself says that somebody has the camera, it is in use, though no such program is in the list.
    /// </summary>
    [Test]
    public async Task HeldByTheUtilitysOwnWord_IsInUse()
    {
        var starting = _driver.QualifyAsync(CancellationToken.None);
        await _camera.EndAStillAsync(255, "ERROR: *** failed to acquire camera /base/soc/x ***\n");
        await FakeStillChild.OutcomeOfAsync(starting);

        Assert.That(await ModuleAsync(), Is.EqualTo(Down(PartReason.InUse)));
    }

    /// <summary>
    /// A program that was using the camera at the start and holds no memory in two later looks can't end any more, and
    /// the camera can't be closed from the second of them on.
    /// </summary>
    [Test]
    public async Task AProgramThatGetsStuckLater_IsSaidToBe()
    {
        _camera.Answer = _ => Program(memory: 48_000_000);
        await StartInVainAsync();

        _camera.Answer = _ => Empty;
        await TakeTheNextTrialAsync(startsNothing: true);
        var afterOneLook = await ModuleAsync();
        await TakeTheNextTrialAsync(startsNothing: true);

        Assert.That(afterOneLook, Is.EqualTo(Down(PartReason.InUse)));
        Assert.That(await ModuleAsync(), Is.EqualTo(Down(PartReason.CannotClose)));
    }

    /// <summary>
    /// A program without memory of which every thread has ended is only a name in the list, and the still comes. With
    /// one thread left in any other state, or none that can be read, it is there.
    /// </summary>
    [TestCase(new[] { ThreadState.Terminated, ThreadState.Terminated }, null)]
    [TestCase(new[] { ThreadState.Terminated, ThreadState.Wait }, PartReason.CannotClose)]
    [TestCase(new ThreadState[0], PartReason.CannotClose)]
    public async Task AProgramWithoutMemory_IsGoneOnlyWithItsThreads(ThreadState[] threads, PartReason? expected)
    {
        _camera.Answer = _ => CameraPrograms.OnTheBoard.FindAmong([Empty with { Threads = threads }]);

        var starting = _driver.QualifyAsync(CancellationToken.None);
        if (expected is null)
            await _camera.SeeTheStillComeAsync(starting, starts: 1);
        else
            await SeeItRefusedAsync(starting);

        Assert.That(await ModuleAsync(),
            Is.EqualTo(expected is { } reason ? Down(reason) : PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// The list gives the program that still uses the camera before one that holds nothing, whichever comes first in
    /// it.
    /// </summary>
    [Test]
    public void TheListTellsOfTheOneInUseFirst()
    {
        var inUse = Program(memory: 48_000_000) with { Id = 4712 };

        var found = CameraPrograms.OnTheBoard.FindAmong([Empty, inUse]);

        Assert.That(found?.Id, Is.EqualTo(4712));
    }

    /// <summary>
    /// The note tells the program's memory in the first look at it and in the last, and it is told once, however long
    /// the program stays.
    /// </summary>
    [Test]
    public async Task TheNote_TellsBothMemories_Once()
    {
        _camera.Answer = look => Program(memory: look == 1 ? 48_000_000 : 31_000_000);
        await StartInVainAsync();
        await TakeTheNextTrialAsync(startsNothing: true);
        await TakeTheNextTrialAsync(startsNothing: true);

        var told = _journal.Notes.Where(note => note.Failure is not null).ToList();
        Assert.That(told.Select(note => note.Failure?.Program),
            Is.EqualTo(new[] { new SeenProgram(Empty.Name, Empty.Id, 48_000_000, 31_000_000) }));
    }

    /// <summary>The program in the way, with this much memory, started then.</summary>
    private static RunningProgram Program(long? memory, DateTime? startedAt = null) => new(4711, "rpicam-vid")
    {
        MemoryBytes = memory,
        StartedAtUtc = startedAt ?? StartedAt
    };

    /// <summary>The module down, for this reason.</summary>
    private static PartHealth Down(PartReason reason) =>
        new(DevicePart.CameraModule, PartCondition.Unavailable, reason);

    /// <summary>What the driver says of the module now.</summary>
    private async Task<PartHealth> ModuleAsync()
    {
        var health = await _driver.CheckHealthAsync(CancellationToken.None);
        return health.Single(answer => answer.Part == DevicePart.CameraModule);
    }

    /// <summary>Starts the driver while a program stays there for the whole first wait.</summary>
    private Task StartInVainAsync() => SeeItRefusedAsync(_driver.QualifyAsync(CancellationToken.None));

    /// <summary>Sees this start refused after the last look of its wait, with nothing started.</summary>
    private async Task SeeItRefusedAsync(Task starting)
    {
        await _camera.MoveOverLooksAsync(LastLook - 1);
        Assert.That(await _camera.RefusalOfAsync(starting, startsBefore: 0), Is.InstanceOf<PartFailedException>());
    }

    /// <summary>Lets the camera rest until its next trial is due, and takes it.</summary>
    private async Task TakeTheNextTrialAsync(bool startsNothing)
    {
        _camera.Clock.Advance(CameraModuleState.FailureHoldOff);
        Assert.That(_driver.IsTrialDue, Is.True, "no look was due");
        await FakeStillChild.OutcomeOfAsync(_driver.TakeTrialAsync(CancellationToken.None));
        if (startsNothing) Assert.That(_camera.Starts, Is.Zero, "a child was started");
    }
}

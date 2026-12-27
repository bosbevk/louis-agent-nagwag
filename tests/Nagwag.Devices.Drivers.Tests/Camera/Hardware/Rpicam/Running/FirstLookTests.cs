using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Tests.Camera.Fakes;
using Nagwag.Devices.Drivers.Tests.Camera.Notes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Running;

/// <summary>
/// The first still since the program started looks every quarter of a second, for five seconds, until no camera program
/// runs any more, and what the last look says counts.
/// </summary>
public sealed class FirstLookTests
{
    /// <summary>The number of the look that comes when the five seconds are over.</summary>
    private const int LastLook = 21;

    /// <summary>A camera program left over from before.</summary>
    private static readonly RunningProgram LeftOver = new(4711, "rpicam-still");

    /// <summary>What a look throws when it can't read the list.</summary>
    private static readonly Exception Unreadable = new UnauthorizedAccessException();

    private LookingCamera _camera = null!;

    /// <summary>A camera that has taken no still yet.</summary>
    [SetUp]
    public void MakeTheCamera() => _camera = new LookingCamera();

    /// <summary>Lets the camera go.</summary>
    [TearDown]
    public void DisposeTheCamera() => _camera.Dispose();

    /// <summary>A first look that fails is asked again, and the still comes once the next one finds none.</summary>
    [Test]
    public async Task AFirstLookThatFails_IsAskedAgain_AndTheStillComes()
    {
        _camera.Answer = look => look == 1 ? throw Unreadable : null;

        var asked = _camera.AskAsync();
        await _camera.MoveToTheNextLookAsync();

        await _camera.SeeTheStillComeAsync(asked, starts: 1);
    }

    /// <summary>
    /// When every look fails for five seconds, nothing is started, and the still is a start that failed.
    /// </summary>
    [Test]
    public async Task WhenEveryLookFails_NothingIsStarted()
    {
        _camera.Answer = _ => throw Unreadable;

        var outcome = await OutcomeAfterTheLastLookAsync();

        Assert.That(outcome,
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.StartFailed).And.Property(nameof(Exception.InnerException)).SameAs(Unreadable));
    }

    /// <summary>When only the last look finds a program, the still is held elsewhere, by that one.</summary>
    [Test]
    public async Task WhenOnlyTheLastLookFindsAProgram_ItIsHeldElsewhere()
    {
        _camera.Answer = look => look < LastLook ? throw Unreadable : LeftOver;

        var outcome = await OutcomeAfterTheLastLookAsync();

        Assert.That(outcome,
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.HeldElsewhere).And.Property(nameof(CaptureFailedException.Detail))
                .EqualTo("4711 rpicam-still"));
    }

    /// <summary>When the last look fails after others found a program, the still is a start that failed.</summary>
    [Test]
    public async Task WhenTheLastLookFails_ItIsAStartThatFailed()
    {
        _camera.Answer = look => look < LastLook ? LeftOver : throw Unreadable;

        var outcome = await OutcomeAfterTheLastLookAsync();

        Assert.That(outcome,
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.StartFailed).And.Property(nameof(Exception.InnerException)).SameAs(Unreadable));
    }

    /// <summary>
    /// A program that can't end holds no memory at any look, and the first look, in a program that has only just
    /// started, takes a second longer than the last. It is still called stuck, and not a camera in use.
    /// </summary>
    [Test]
    public async Task WhenTheFirstLookIsSlow_AStuckProgramIsStillSaidToBeStuck()
    {
        var stuck = LeftOver with
        {
            StartedAtUtc = new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc),
            MemoryBytes = 0
        };
        _camera.Answer = look =>
        {
            if (look == 1) _camera.Clock.Advance(TimeSpan.FromSeconds(1));
            return stuck;
        };

        var asked = _camera.AskAsync();
        while (await _camera.WaitsForAnotherLookAsync(asked))
            await _camera.MoveToTheNextLookAsync();

        Assert.That(await _camera.RefusalOfAsync(asked, startsBefore: 0),
            Is.TypeOf<CaptureFailedException>().With.Property(nameof(CaptureFailedException.Cause))
                .EqualTo(CameraCause.Unreapable));
    }

    /// <summary>
    /// A stop during the wait ends it at once, with nothing started and no child held, though the program still runs.
    /// </summary>
    [Test]
    public async Task AStopDuringTheWait_EndsItAtOnce()
    {
        _camera.Answer = _ => LeftOver;
        var watch = QuietWatch.BuildOver(new CameraHeat(HeatLimits.Highest, _camera.Clock));
        var driver = new CameraDriver(_camera.Hardware, watch, new RecordingCameraJournal(), _camera.Clock);
        var qualifying = driver.QualifyAsync(CancellationToken.None);
        await _camera.MoveOverLooksAsync(8);

        // The clock stands still from here on, two seconds in.
        var stopping = driver.StopAsync(CancellationToken.None);
        var refusal = await _camera.RefusalOfAsync(qualifying, startsBefore: 0);
        var stopped = await FakeStillChild.OutcomeOfAsync(stopping);

        Assert.Multiple(() =>
        {
            Assert.That(refusal, Is.InstanceOf<OperationCanceledException>());
            Assert.That(stopped, Is.Null);
            Assert.That(_camera.Hardware.HoldsAChild, Is.False);
        });
    }

    /// <summary>
    /// How the first still ended once five seconds of looks were over, after seeing that nothing was started.
    /// </summary>
    private async Task<Exception?> OutcomeAfterTheLastLookAsync()
    {
        var asked = _camera.AskAsync();
        await _camera.MoveOverLooksAsync(LastLook - 1);
        return await _camera.RefusalOfAsync(asked, startsBefore: 0);
    }
}

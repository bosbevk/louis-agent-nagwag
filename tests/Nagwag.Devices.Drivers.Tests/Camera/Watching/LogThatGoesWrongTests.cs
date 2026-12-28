using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Notes;
using Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

namespace Nagwag.Devices.Drivers.Tests.Camera.Watching;

/// <summary>
/// What a round of the watch finds is decided first and told after. So a log that hangs or throws holds up no closing,
/// and a round that breaks is in it once.
/// </summary>
public sealed class LogThatGoesWrongTests
{
    /// <summary>How long real time is given for a look that must not come, which takes a moment when it does.</summary>
    private static readonly TimeSpan LongEnoughForALook = TimeSpan.FromMilliseconds(500);

    // Made anew, so a test whose camera never came lets go of none before it.
    private WatchedCamera _camera = new();

    /// <summary>What the log does.</summary>
    public enum Wrong
    {
        /// <summary>It holds whoever writes to it.</summary>
        Hangs,

        /// <summary>It throws at whoever writes to it.</summary>
        Throws
    }

    /// <summary>Lets a log go that still hangs.</summary>
    [TearDown]
    public void LetTheLogGo() => _camera.Journal.LetGo();

    /// <summary>
    /// While the clock is moved to the next round, that round doesn't get to its look at the camera. One that did could
    /// go on on the very thread that moves the clock, so a driver that waited for its log would hang the test itself.
    /// </summary>
    [Test]
    public async Task TheRoundsLook_WaitsUntilNobodyMovesTheClock()
    {
        _camera = await WatchedCamera.QualifiedAsync();
        using var looked = new ManualResetEventSlim();
        _camera.Looked.BeforeALook = looked.Set;

        // Called on the thread that moves the clock, and last in that move, since the round's own beat was set before.
        var lookedDuringTheMove = false;
        await using var endOfTheMove = _camera.Clock.CreateTimer(
            _ => lookedDuringTheMove = looked.Wait(LongEnoughForALook), null, _camera.UntilTheNextRound,
            Timeout.InfiniteTimeSpan);
        var look = await _camera.BeginTheNextRoundAsync();
        Assert.That(lookedDuringTheMove, Is.False, "the round looked at the camera while the clock was being moved");

        look.LetGo();
        await _camera.AssertRoundEndsAsync();
        Assert.That(looked.IsSet, Is.True, "the round looked at the camera once it could");
    }

    /// <summary>
    /// In the very round that reads 75, the look at the camera's power breaks and the log goes wrong as that is told.
    /// The camera closes all the same, and its health says so.
    /// </summary>
    [Test]
    public async Task TooHot_WhileTheLogGoesWrong_AndTheCameraCloses([Values] Wrong wrong)
    {
        (_camera, _) = await WatchedCamera.OpenAsync();
        await _camera.RunOnToJustBeforeTheNextRoundAsync();
        MakeTheLogGo(wrong);
        _camera.Looked.LookFault = new IOException();
        _camera.Pi.Show(75);

        var look = await _camera.BeginTheNextRoundAsync();
        look.LetGo();
        await AssertToldAsync(CameraFinding.RoundBroke);

        // The 75 is judged beside that look, and the clock moves on for one check only.
        await WatchBench.AssertBecomesAsync(() => _camera.Heat.JudgeNow() is HeatStage.Stopped, "75 was never judged");
        await _camera.AssertClosesNowAsync();

        _camera.Looked.LookFault = null;
        Assert.That(await _camera.ModuleAsync(),
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Unavailable, PartReason.Overheated)));
    }

    /// <summary>
    /// Somebody else's program switches a resting camera on. The camera no longer counts as resting, and the health
    /// says who is there, while the log hangs over the line that tells it.
    /// </summary>
    [Test]
    public async Task AnotherProgram_IsDecidedOn_BeforeItIsTold()
    {
        // The start's photo came after the first round, so the second is the one that sees the camera rest since.
        _camera = await WatchedCamera.QualifiedAsync();
        await _camera.GoThroughTheNextRoundAsync();
        Assert.That(_camera.Heat.RestNow(), Is.Not.Null, "it rests first");
        _camera.Stills.SetAnotherProgram(new CaptureFailedException(CameraCause.HeldElsewhere)
        {
            Program = new SeenProgram("somebodys-vid", 4711, 48_000_000, 31_000_000)
        });
        _camera.Power.Show(CameraPowerStatus.On);
        MakeTheLogGo(Wrong.Hangs);

        var look = await _camera.BeginTheNextRoundAsync();
        look.LetGo();
        await AssertToldAsync(CameraFinding.AnotherProgram);

        Assert.That(_camera.Heat.RestNow(), Is.Null, "it still counts as resting");
        Assert.That((await _camera.ModuleAsync()).Reason, Is.EqualTo(PartReason.InUse));
    }

    /// <summary>
    /// Three rounds in a row break, and that is told once, with what broke them. After a round that ends well the next
    /// one that breaks is told again. The camera was at rest, and nobody knows that any more once a round broke.
    /// </summary>
    [Test]
    public async Task RoundsThatBreak_AreToldOnce_UntilOneEndsWell()
    {
        _camera = await WatchedCamera.QualifiedAsync();
        var broke = new IOException("the look broke");
        await _camera.GoThroughTheNextRoundAsync();
        var restBefore = _camera.Heat.RestNow();

        await GoThroughRoundsThatBreakAsync(3, broke);
        var (first, restAfter) = (Broken(), _camera.Heat.RestNow());
        await _camera.GoThroughTheNextRoundAsync();
        await GoThroughRoundsThatBreakAsync(2, broke);

        Assert.That(first.Select(note => note.Failure?.InnerException), Is.EqualTo(new[] { broke }));
        Assert.That(Broken(), Has.Count.EqualTo(2));
        Assert.That((restBefore is null, restAfter is null), Is.EqualTo((false, true)), "whether nobody knew its rest");
    }

    /// <summary>
    /// The camera is on, and three rounds in a row can't read who has it. That is told once, and again after a round
    /// that could.
    /// </summary>
    [Test]
    public async Task RoundsThatCantLook_AreToldOnce_UntilOneCan()
    {
        _camera = await WatchedCamera.QualifiedAsync();
        _camera.Power.Show(CameraPowerStatus.On);
        var unread = new CaptureFailedException(CameraCause.ReadFailed);

        _camera.Stills.SetAnotherProgram(unread);
        for (var round = 0; round < 3; round++) await _camera.GoThroughTheNextRoundAsync();
        var first = _camera.Journal.Findings.Count(finding => finding is CameraFinding.StillFailed);
        _camera.Stills.SetAnotherProgram(null);
        await _camera.GoThroughTheNextRoundAsync();
        _camera.Stills.SetAnotherProgram(unread);
        await _camera.GoThroughTheNextRoundAsync();

        var second = _camera.Journal.Findings.Count(finding => finding is CameraFinding.StillFailed);
        Assert.That((first, second), Is.EqualTo((1, 2)));
    }

    /// <summary>Has the log go wrong this way from now on.</summary>
    private void MakeTheLogGo(Wrong wrong)
    {
        if (wrong is Wrong.Hangs) _camera.Journal.Hang();
        else _camera.Journal.Break();
    }

    /// <summary>Goes through this many rounds whose look at the camera breaks with this, and mends it.</summary>
    private async Task GoThroughRoundsThatBreakAsync(int rounds, Exception broke)
    {
        _camera.Looked.LookFault = broke;
        for (var round = 0; round < rounds; round++) await _camera.GoThroughTheNextRoundAsync();
        _camera.Looked.LookFault = null;
    }

    /// <summary>Waits until the log was asked to write this.</summary>
    private Task AssertToldAsync(CameraFinding finding) =>
        WatchBench.AssertBecomesAsync(() => _camera.Journal.Findings.Contains(finding), $"{finding} was never told");

    /// <summary>Every note of a round that broke.</summary>
    private IReadOnlyList<CameraNote> Broken() =>
        [.. _camera.Journal.Notes.Where(note => note.Finding is CameraFinding.RoundBroke)];
}

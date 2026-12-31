using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Fakes;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Children;

/// <summary>
/// A camera program that can be asked to end is asked first, with "x" and a line end. It is killed only when 3 s have
/// gone by, and has 2 s more to be seen gone; a single photo can't be asked and is killed at the end of its own time.
/// </summary>
public sealed class AskedToEndTests
{
    /// <summary>How long a program that was asked may take.</summary>
    private static readonly TimeSpan Asking = TimeSpan.FromSeconds(3);

    /// <summary>How long one that was killed may take to be seen gone.</summary>
    private static readonly TimeSpan Reaping = TimeSpan.FromSeconds(2);

    private static readonly TimeSpan Tick = TimeSpan.FromTicks(1);

    /// <summary>How long real time is given for something that must not have happened yet.</summary>
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(100);

    /// <summary>How long a test waits in real time for something that must happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private FakeTimeProvider _clock = null!;
    private ChildReaper _reaper = null!;
    private FakeStillChild _program = null!;
    private ScriptedInput _input = null!;

    /// <summary>A reaper on the camera's own limits, and one running program that can be asked to end.</summary>
    [SetUp]
    public void MakeTheReaper()
    {
        _clock = new FakeTimeProvider();
        _reaper = new ChildReaper(RpicamLimits.Provisional, _clock);

        var started = new List<FakeStillChild>();
        FakeStillChild.StartingInto(started)([]);
        _program = started.Single();
        _input = new ScriptedInput();
        _program.Input = _input;
    }

    /// <summary>Lets the reaper and the program go.</summary>
    [TearDown]
    public void LetThemGo()
    {
        _reaper.Dispose();
        _program.Dispose();
        _input.Dispose();
    }

    /// <summary>
    /// A program that ends by itself a tick before its 3 s are over is never killed. It was asked once, and its input
    /// stayed open for as long as it ran.
    /// </summary>
    [Test]
    public async Task AProgramThatEndsWhenAsked_IsNeverKilled()
    {
        var ending = _reaper.EndAsync(_program);
        await UntilAskedAsync();

        _clock.Advance(Asking - Tick);
        await Task.Delay(Moment);
        bool openWhileItRan = !_input.IsClosed;
        _program.Exit(0, []);
        bool gone = await AnswerOfAsync(ending);

        Assert.Multiple(() =>
        {
            Assert.That(_program.Kills, Is.Zero, "it was killed, though it was ending");
            Assert.That(_input.Received, Is.EqualTo("x\n"));
            Assert.That(openWhileItRan, Is.True, "its input was closed while it still ran");
            Assert.That(gone, Is.True);
            Assert.That(_reaper.HoldsAChild, Is.False);
            Assert.That(_program.IsDisposed, Is.True);
        });
    }

    /// <summary>A program that doesn't listen is killed once, at 3 s and not a tick sooner, and is gone.</summary>
    [Test]
    public async Task AProgramThatIgnoresTheAsking_IsKilledAtThreeSeconds()
    {
        var ending = _reaper.EndAsync(_program);
        await UntilAskedAsync();

        await PassItsThreeSecondsAsync();
        bool gone = await AnswerOfAsync(ending);

        Assert.Multiple(() =>
        {
            Assert.That(gone, Is.True);
            Assert.That(_program.Kills, Is.EqualTo(1));
            Assert.That(_reaper.HoldsAChild, Is.False);
        });
    }

    /// <summary>
    /// A killed program's 2 s count from the kill, so one that goes 1.9 s after it is gone, and isn't kept.
    /// </summary>
    [Test]
    public async Task AProgramThatGoesJustAfterItsKill_IsGone()
    {
        _program.ShrugsOffKill = true;
        var ending = _reaper.EndAsync(_program);
        await UntilAskedAsync();
        await PassItsThreeSecondsAsync();

        _clock.Advance(TimeSpan.FromSeconds(1.9));
        await Task.Delay(Moment);
        bool answeredTooSoon = ending.IsCompleted;
        _program.Exit(FakeStillChild.KilledExit, []);
        bool gone = await AnswerOfAsync(ending);

        Assert.Multiple(() =>
        {
            Assert.That(answeredTooSoon, Is.False, "it was given up on before its 2 s after the kill were over");
            Assert.That(gone, Is.True);
            Assert.That(_reaper.HoldsAChild, Is.False);
        });
    }

    /// <summary>
    /// A program that neither listens nor dies is given up on at 5 s in all and not a tick sooner. It is kept until it
    /// does go.
    /// </summary>
    [Test]
    public async Task AProgramThatNeverGoes_IsGivenUpOnAtFiveSeconds_AndKept()
    {
        _program.ShrugsOffKill = true;
        var ending = _reaper.EndAsync(_program);
        await UntilAskedAsync();
        await PassItsThreeSecondsAsync();

        _clock.Advance(Reaping - Tick);
        await Task.Delay(Moment);
        bool answeredTooSoon = ending.IsCompleted;
        _clock.Advance(Tick);
        bool gone = await AnswerOfAsync(ending);
        bool heldWhileItRan = _reaper.HoldsAChild;
        _program.Exit(FakeStillChild.KilledExit, []);

        Assert.Multiple(() =>
        {
            Assert.That(answeredTooSoon, Is.False, "it was given up on before its 5 s were over");
            Assert.That(gone, Is.False);
            Assert.That(heldWhileItRan, Is.True, "nobody holds a program that may still have the camera");
            Assert.That(_reaper.HoldsAChild, Is.False);
        });
    }

    /// <summary>
    /// A program that couldn't be asked because its input is broken counts as asked. It may be healthy, so it keeps its
    /// 3 s, and only then is it killed.
    /// </summary>
    [TestCase(InputFault.BreaksAtTheWrite)]
    [TestCase(InputFault.BreaksAtTheFlush)]
    [TestCase(InputFault.NeverComesBack)]
    public async Task AProgramWhoseInputIsBroken_CountsAsAsked(InputFault fault)
    {
        _input = new ScriptedInput(fault);
        _program.Input = _input;
        var ending = _reaper.EndAsync(_program);
        await UntilAskedAsync();

        await PassItsThreeSecondsAsync();

        Assert.That(await AnswerOfAsync(ending), Is.True);
        Assert.That(_program.Kills, Is.EqualTo(1));
    }

    /// <summary>
    /// A program nobody can tell has ended keeps its 3 s all the same, since it may still be at work, and is then
    /// killed and kept.
    /// </summary>
    [Test]
    public async Task AProgramNobodyCanWaitFor_KeepsItsThreeSecondsToo()
    {
        _program.WaitFailure = new NotSupportedException();
        var ending = _reaper.EndAsync(_program);
        await UntilAskedAsync();

        await PassItsThreeSecondsAsync();

        Assert.That(await AnswerOfAsync(ending), Is.False);
        Assert.That(_program.Kills, Is.EqualTo(1));
    }

    /// <summary>
    /// A single photo that hangs has had its own time by then, and it can't be asked. It is killed at once, before the
    /// clock moves on.
    /// </summary>
    [Test]
    public async Task ASinglePhotoAtTheEndOfItsTime_IsKilledAtOnce()
    {
        var started = new List<FakeStillChild>();
        var settings = new StillSettings();
        using var camera = new RpicamCameraHardware(settings, RpicamLimits.Provisional, _clock,
            FakeStillChild.StartingInto(started), () => null);
        var photo = camera.CaptureStillAsync(PictureRequest.Usual, CancellationToken.None);

        _clock.Advance(settings.ColdTimeout);

        Assert.That(await FakeStillChild.OutcomeOfAsync(photo), Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.TimedOut));
        Assert.Multiple(() =>
        {
            Assert.That(started.Single().Kills, Is.EqualTo(1));
            Assert.That(started.Single().Input, Is.Null, "a photo's program was given an input");
        });
    }

    /// <summary>
    /// Waits until the program was asked, before a test moves the clock. Its 3 s have begun by then.
    /// </summary>
    private Task UntilAskedAsync() => UntilAsync(_input.Asked, "the program was never asked to end");

    /// <summary>
    /// Takes the clock to the end of the program's 3 s, with no kill a tick before, and waits for the kill.
    /// </summary>
    private async Task PassItsThreeSecondsAsync()
    {
        _clock.Advance(Asking - Tick);
        await Task.Delay(Moment);
        Assert.That(_program.Kills, Is.Zero, "it was killed before its 3 s were over");

        _clock.Advance(Tick);
        await UntilAsync(_program.Killed, "the program was never killed");
    }

    /// <summary>What an ending the test has already decided answers.</summary>
    private static async Task<bool> AnswerOfAsync(Task<bool> ending)
    {
        await UntilAsync(ending, "the ending never came back");
        return await ending;
    }

    /// <summary>Waits for this in real time, or fails the test with these words.</summary>
    private static async Task UntilAsync(Task happened, string otherwise)
    {
        var first = await Task.WhenAny(happened, Task.Delay(Patience));
        Assert.That(first, Is.SameAs(happened), otherwise);
    }
}

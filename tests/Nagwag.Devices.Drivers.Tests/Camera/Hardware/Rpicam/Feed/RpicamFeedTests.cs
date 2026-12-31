using System.Text;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Feed;

/// <summary>
/// An open camera's program gives its pictures in order, and whatever goes wrong with it is told at every read from
/// then on. Closing it asks the program to end, and its pictures and errors are read until it is gone.
/// </summary>
public sealed class RpicamFeedTests
{
    /// <summary>The words of the camera's program when the board has no room for its pictures.</summary>
    private const string NoMemory = "ERROR: *** failed to allocate capture buffers for stream ***";

    private OpenedProgram _camera = null!;

    /// <summary>A port that has started nothing yet.</summary>
    [SetUp]
    public void MakeThePort() => _camera = new OpenedProgram();

    /// <summary>Lets the port go.</summary>
    [TearDown]
    public void LetItGo() => _camera.Dispose();

    /// <summary>Each picture comes once and in order, with its bytes, its moment and its warmth.</summary>
    [Test]
    public async Task EachPicture_ComesOnce_AndInOrder()
    {
        var (feed, program) = await _camera.OpenAsync();
        _camera.SendPicture(program);
        long first = _camera.Clock.GetTimestamp();
        _camera.SendPicture(program);

        var one = await feed.ReadAsync(CancellationToken.None);
        var two = await feed.ReadAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(one.Jpeg, Is.EqualTo(WrittenByTheCamera.Jpeg()));
            Assert.That(one.SensorTimestamp, Is.EqualTo(first));
            Assert.That(two.SensorTimestamp, Is.EqualTo(_camera.Clock.GetTimestamp()));
            Assert.That((two.SensorCelsius, two.HasLightSettled), Is.EqualTo(((double?)40, true)));
        });
    }

    /// <summary>A read that is called off ends only its own wait, and the next picture still comes.</summary>
    [Test]
    public async Task AReadThatIsCalledOff_LosesNoPicture()
    {
        var (feed, program) = await _camera.OpenAsync();
        using var leaving = new CancellationTokenSource();
        var read = feed.ReadAsync(leaving.Token);
        await leaving.CancelAsync();
        Assert.That(await FakeStillChild.OutcomeOfAsync(read), Is.InstanceOf<OperationCanceledException>());

        _camera.SendPicture(program);

        Assert.That((await feed.ReadAsync(CancellationToken.None)).SensorTimestamp,
            Is.EqualTo(_camera.Clock.GetTimestamp()));
    }

    /// <summary>
    /// A program that ends by itself has failed, with a good exit too, and is named by its own words. The picture it
    /// was in the middle of goes to nobody, and a later read hears the same.
    /// </summary>
    [TestCase(255, "ERROR: *** something else ***", CameraCause.ExitFailed)]
    [TestCase(0, "", CameraCause.ExitFailed)]
    [TestCase(255, "ERROR: *** failed to acquire camera imx708 ***", CameraCause.HeldElsewhere)]
    [TestCase(255, NoMemory, CameraCause.NoCameraMemory)]
    public async Task AProgramThatEndsByItself_HasFailed_AndIsNamedByItsWords(int exit, string said, CameraCause cause)
    {
        var (feed, program) = await _camera.OpenAsync();

        program.Exit(exit, WrittenByTheCamera.Jpeg()[..500], said);

        var failure = await FakeStillChild.OutcomeOfAsync(feed.ReadAsync(CancellationToken.None));
        Assert.That(failure, Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(cause)
            .And.Property(nameof(CaptureFailedException.Detail)).EqualTo(said));
        Assert.That(await OpenedProgram.CauseOfAsync(feed.ReadAsync(CancellationToken.None)), Is.EqualTo(cause));
    }

    /// <summary>
    /// A program ends, or its pipe breaks, in the middle of the text about a picture. What that text had said of the
    /// camera's warmth goes with the failure, but never a number that was cut off itself.
    /// </summary>
    [Test]
    public async Task ATextCutOffByTheEnd_StillSaysHowWarmTheCameraWas([Values] bool pipeBreaks,
        [Values] bool numberIsCutOff)
    {
        var (feed, program) = await _camera.OpenAsync();
        string text = numberIsCutOff ? "SensorTemperature=60" : "SensorTemperature=60.000000\nSensorTi";
        byte[] written = [.. WrittenByTheCamera.Jpeg(), .. Encoding.ASCII.GetBytes(text)];

        if (pipeBreaks)
        {
            program.WriteOutput(written);
            program.FailOutput(new NotSupportedException());
        }
        else
        {
            program.Exit(1, written);
        }

        var failure = await FakeStillChild.OutcomeOfAsync(feed.ReadAsync(CancellationToken.None));
        Assert.That(failure, Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.SensorCelsius)).EqualTo(numberIsCutOff ? null : (double?)60));
    }

    /// <summary>
    /// A program that lets go of its output and runs on is told as one that couldn't be read, once the time to see it
    /// go is over.
    /// </summary>
    [Test]
    public async Task AProgramThatLetsGoOfItsOutput_AndRunsOn_CantBeRead()
    {
        var (feed, program) = await _camera.OpenAsync();
        program.CloseItsPipes();
        await program.EndAwaited.WaitAsync(TimeSpan.FromSeconds(5));

        _camera.Clock.Advance(RpicamLimits.Provisional.ReapBound);

        Assert.That(await OpenedProgram.CauseOfAsync(feed.ReadAsync(CancellationToken.None)),
            Is.EqualTo(CameraCause.ReadFailed));
    }

    /// <summary>A pipe that breaks in a way nobody foresaw is told too, with what went wrong.</summary>
    [Test]
    public async Task APipeThatBreaksInAnUnforeseenWay_IsTold()
    {
        var (feed, program) = await _camera.OpenAsync();
        var odd = new NotSupportedException();

        program.FailOutput(odd);

        var failure = await FakeStillChild.OutcomeOfAsync(feed.ReadAsync(CancellationToken.None));
        Assert.That(failure, Is.TypeOf<CaptureFailedException>()
            .With.Property(nameof(CaptureFailedException.Cause)).EqualTo(CameraCause.ReadFailed)
            .And.InnerException.SameAs(odd));
    }

    /// <summary>A camera that sends the same old moment again is broken, though it goes on sending.</summary>
    [Test]
    public async Task AMomentThatComesTwice_IsABrokenOne()
    {
        var (feed, program) = await _camera.OpenAsync();

        program.WriteOutput(WrittenByTheCamera.PictureAt(_camera.Clock));

        Assert.That(await OpenedProgram.CauseOfAsync(feed.ReadAsync(CancellationToken.None)),
            Is.EqualTo(CameraCause.TimeInvalid));
    }

    /// <summary>
    /// A program whose picture was broken writes on until it has ended. All of that is read away, or it would stand
    /// still on a full pipe and have to be killed.
    /// </summary>
    [Test]
    public async Task WhatAProgramWrites_AfterABrokenPicture_IsReadAway()
    {
        var (feed, program) = await _camera.OpenAsync();
        program.WriteOutput(WrittenByTheCamera.PictureAt(_camera.Clock));
        Assert.That(await OpenedProgram.CauseOfAsync(feed.ReadAsync(CancellationToken.None)),
            Is.EqualTo(CameraCause.TimeInvalid));

        for (int more = 0; more < 3; more++) program.WriteOutput(new byte[64 * 1024]);

        await OpenedProgram.BecomesAsync(() => !program.HasOutputWaiting, "what it still wrote was left in its pipe");
    }

    /// <summary>
    /// A closed feed's program is asked once, however often it is closed, and never killed when it goes. A read still
    /// waiting fails, and what it still wrote while it ended goes to nobody.
    /// </summary>
    [Test]
    public async Task AClosedFeed_AsksItsProgramOnce_AndFailsAReadStillWaiting()
    {
        var (feed, program) = await _camera.OpenAsync();
        var waiting = feed.ReadAsync(CancellationToken.None);

        var closing = feed.DisposeAsync().AsTask();
        var again = feed.DisposeAsync().AsTask();
        await OpenedProgram.AskedAsync(program);
        var told = await FakeStillChild.OutcomeOfAsync(waiting);
        _camera.SendPicture(program);
        program.Exit(0, []);

        Assert.That(await FakeStillChild.OutcomeOfAsync(Task.WhenAll(closing, again)), Is.Null);
        Assert.Multiple(() =>
        {
            Assert.That(told, Is.TypeOf<ObjectDisposedException>());
            Assert.That(OpenedProgram.HeardBy(program), Is.EqualTo("x\n"));
            Assert.That(program.Kills, Is.Zero);
            Assert.That(_camera.Port.HoldsAChild, Is.False);
        });
    }

    /// <summary>
    /// A program that won't go is given up on, the closing comes back without a word, and no other is started beside it
    /// until it is gone.
    /// </summary>
    [Test]
    public async Task AProgramThatWontGo_IsHeld_AndNoOtherIsStarted()
    {
        var (feed, program) = await _camera.OpenAsync();
        program.ShrugsOffKill = true;
        var closing = feed.DisposeAsync().AsTask();
        await OpenedProgram.AskedAsync(program);
        _camera.Clock.Advance(RpicamLimits.Provisional.AskBound);
        await program.Killed.WaitAsync(TimeSpan.FromSeconds(5));

        _camera.Clock.Advance(RpicamLimits.Provisional.ReapBound);

        Assert.That(await FakeStillChild.OutcomeOfAsync(closing), Is.Null);
        Assert.That(_camera.Port.HoldsAChild, Is.True);
        Assert.That(await OpenedProgram.CauseOfAsync(_camera.Port.OpenAsync(CancellationToken.None)),
            Is.EqualTo(CameraCause.Unreapable));
        Assert.That(_camera.Starts, Is.EqualTo(1));

        program.Exit(FakeStillChild.KilledExit, []);
        Assert.That(_camera.Port.HoldsAChild, Is.False);
        Assert.That(async () => await _camera.OpenAsync(), Throws.Nothing);
    }
}

using Nagwag.Devices.Drivers.Camera.Feed;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Feed.Hanging;

/// <summary>
/// A camera program says it is hot and hangs before that picture is whole. Whoever gives up on it still hears how hot,
/// whether the camera was open already or was only being opened.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HotThenHungTests
{
    private OpenedProgram _camera = null!;

    /// <summary>A port that has started nothing yet.</summary>
    [SetUp]
    public void MakeThePort() => _camera = new OpenedProgram();

    /// <summary>Lets the port go.</summary>
    [TearDown]
    public void LetItGo() => _camera.Dispose();

    /// <summary>A read of an open camera that is called off then says 60, or none when nothing new was said.</summary>
    [TestCase(true, 60)]
    [TestCase(false, null)]
    public async Task ACalledOffRead_SaysWhatTheCameraSaidLast(bool saidSo, double? expected)
    {
        var (feed, program) = await _camera.OpenAsync();
        if (saidSo) await SayHotAndHangAsync(program);
        using var leaving = new CancellationTokenSource();
        var read = feed.ReadAsync(leaving.Token);

        await leaving.CancelAsync();

        Assert.That(await FakeStillChild.OutcomeOfAsync(read), Is.TypeOf<FeedCalledOffException>()
            .With.Property(nameof(FeedCalledOffException.SensorCelsius)).EqualTo(expected));
    }

    /// <summary>
    /// The reader gives up on the camera when its time is over, and the failure is that it took too long and was at
    /// 60.
    /// </summary>
    [Test]
    public async Task TheReader_GivesUpOnIt_WithItsNumber([Values] bool wasOpen)
    {
        int read = 0;
        var reading = Reader().ReadUntilItEndsAsync(_ => ++read > 0, () => { }, CancellationToken.None);
        var program = await _camera.StartedAsync(1);
        if (wasOpen)
        {
            _camera.SendPicture(program);
            await OpenedProgram.BecomesAsync(() => Volatile.Read(ref read) == 1, "the first picture was never read");
        }

        await SayHotAndHangAsync(program);
        _camera.Clock.Advance(FeedLimits.Provisional.LongestOpening);
        await OpenedProgram.AskedAsync(program);
        program.Exit(0, []);

        var failure = await reading.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That((failure?.Cause, failure?.SensorCelsius), Is.EqualTo(((CameraCause?)CameraCause.TimedOut, 60d)));
    }

    /// <summary>The program of an opening won't end either. Its number is told all the same.</summary>
    [Test]
    public async Task AnOpeningWhoseProgramWontEnd_IsToldWithItsNumber()
    {
        using var leaving = new CancellationTokenSource();
        var opening = _camera.Port.OpenAsync(leaving.Token);
        var program = await _camera.StartedAsync(1);
        program.ShrugsOffKill = true;
        await SayHotAndHangAsync(program);

        await leaving.CancelAsync();
        await FeedEndingAsync(opening);

        var failure = await FakeStillChild.OutcomeOfAsync(opening) as CaptureFailedException;
        Assert.That((failure?.Cause, failure?.SensorCelsius),
            Is.EqualTo(((CameraCause?)CameraCause.Unreapable, 60d)));
    }

    /// <summary>The one that reads the camera, over this port and with the limits it has.</summary>
    private FeedReader Reader() => new(_camera.Port, FeedLimits.Provisional, _camera.Clock);

    /// <summary>
    /// Has this program write a picture and that it is at 60, and stop in the middle of its next line. It comes back
    /// once all but that line was dealt with.
    /// </summary>
    private static async Task SayHotAndHangAsync(FakeStillChild program)
    {
        program.WriteOutput([.. WrittenByTheCamera.Jpeg(), .. "SensorTemperature=60.000000\n"u8]);

        // Only once the piece before it was dealt with is this one taken.
        program.WriteOutput("SensorTi"u8.ToArray());
        await OpenedProgram.BecomesAsync(() => !program.HasOutputWaiting, "the output was never read");
    }

    /// <summary>Moves the clock past every bound of an ending until this has ended.</summary>
    private async Task FeedEndingAsync(Task ending)
    {
        for (int tried = 0; tried < 50 && !ending.IsCompleted; tried++)
        {
            _camera.Clock.Advance(TimeSpan.FromSeconds(1));
            await Task.WhenAny(ending, Task.Delay(20));
        }
    }
}

using System.Device.Gpio;
using System.Diagnostics;
using Nagwag.Devices.Drivers.Gpio;
using Nagwag.Devices.Drivers.Motors.Hardware.Supply;

namespace Nagwag.Devices.Drivers.Tests.Gpio;

/// <summary>
/// The head's two wires on the same pins as the presence lines, over a fake driver: each pin opened its own way and
/// given once, no read in the way of a tap, and every tap long enough for the switch in the motors' supply to see.
/// </summary>
public sealed class GpioHeadLinesTests
{
    private const int HeatSensorPin = 23, SensePin = 25, HeartbeatPin = 8, AnotherPin = 7;

    /// <summary>How many tries each mistake in a tap's timing gets to show itself.</summary>
    private const int Taps = 100;

    /// <summary>The shortest level the switch is promised.</summary>
    private static readonly TimeSpan ShortestTapLevel = TimeSpan.FromMicroseconds(10);

    /// <summary>Far past what a tap needs, and far short of the shortest sleep.</summary>
    private static readonly TimeSpan FarTooLong = TimeSpan.FromMicroseconds(200);

    /// <summary>The most real time a test waits for another thread, far past what any needs.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private FakeGpioDriver _board = null!;
    private GpioLines _pins = null!;

    /// <summary>A board with every pin still closed.</summary>
    [SetUp]
    public void FitTheBoard()
    {
        _board = new FakeGpioDriver();
        _pins = PinsOn(_board);
    }

    /// <summary>Lets a held read go on, and then the pins and the board.</summary>
    [TearDown]
    public void LetTheBoardGo()
    {
        _board.LetReadsGoOn();
        _pins.Dispose();
        _board.Dispose();
    }

    /// <summary>
    /// An output is told low before it is made an output, so the wire never jumps high as it opens, and it opens only
    /// when it is first used.
    /// </summary>
    [Test]
    public void AnOutput_OpensLow_BeforeItsFirstHigh()
    {
        var setLevel = _pins.TakeOutput(HeartbeatPin);
        Assert.That(_board.OpenCalls, Is.Empty, "before it is used");

        setLevel(PinValue.High);

        Assert.That(_board.Told, Is.EqualTo(new[] { "8 Low", "8 is Output", "8 High" }));
    }

    /// <summary>Two outputs each set their own pin, whichever was taken last.</summary>
    [Test]
    public void EachOutput_SetsItsOwnPinAlone()
    {
        var setHeartbeat = _pins.TakeOutput(HeartbeatPin);
        var setAnother = _pins.TakeOutput(AnotherPin);

        setHeartbeat(PinValue.High);
        setAnother(PinValue.High);
        setHeartbeat(PinValue.Low);

        Assert.That(_board.Told,
            Is.EqualTo(new[] { "8 Low", "8 is Output", "8 High", "7 Low", "7 is Output", "7 High", "8 Low" }));
    }

    /// <summary>
    /// Each input has its own pull, so a cut wire of the heat sensor reads as somebody there and a cut sense wire as no
    /// power.
    /// </summary>
    [Test]
    public void EachInput_KeepsItsOwnPull()
    {
        _board.SetLevel(SensePin, PinValue.High);
        var heatSensor = _pins.TakeLine(HeatSensorPin);
        var sense = new GpioSupplySense(_pins, SensePin);

        heatSensor.Read();
        bool isPowerOn = sense.IsPowerOn();
        _board.SetLevel(SensePin, PinValue.Low);
        bool isStillOn = sense.IsPowerOn();

        Assert.Multiple(() =>
        {
            Assert.That(_board.ModesSet,
                Is.EqualTo(new[] { (HeatSensorPin, PinMode.InputPullUp), (SensePin, PinMode.InputPullDown) }));
            Assert.That((isPowerOn, isStillOn), Is.EqualTo((true, false)));
        });
    }

    /// <summary>A read that hangs on one pin holds up no tap on another, and gives its answer once it can.</summary>
    [Test]
    public async Task AHeldReadOnOnePin_DelaysNoTapOnAnother()
    {
        _board.SetLevel(HeatSensorPin, PinValue.High);
        _board.HoldReadsOf(HeatSensorPin);
        var heatSensor = _pins.TakeLine(HeatSensorPin);
        var heartbeat = HeartbeatOn(_pins);
        var reading = Task.Run(heatSensor.Read);
        await AssertEndsAsync(_board.ReadIsHeld, "The read never began.");

        var tapping = Task.Run(heartbeat.MakeEdge);
        await AssertEndsAsync(tapping, "The tap waited for the read.");
        Assert.That((reading.IsCompleted, _board.Rises), Is.EqualTo((false, 1)));

        _board.LetReadsGoOn();
        await AssertEndsAsync(reading, "The read never ended.");
        Assert.That(await reading, Is.True);
    }

    /// <summary>
    /// A pin is given once, whichever way it was taken and whichever way it is asked for again. Another pin is given.
    /// </summary>
    [Test]
    public void APinTakenTwice_IsRefused([Values] bool isOutputFirst, [Values] bool isOutputNext)
    {
        Take(HeartbeatPin, isOutputFirst);

        Assert.That(() => Take(HeartbeatPin, isOutputNext),
            Throws.TypeOf<ArgumentException>().With.Property("ParamName").EqualTo("pin"));
        Assert.That(() => Take(SensePin, isOutputNext), Throws.Nothing);
    }

    /// <summary>
    /// The heartbeat's way and the sense's way both refuse a pin no part of ours may use. The first and the last usable
    /// one are given.
    /// </summary>
    [Test]
    public void APinThatIsntUsable_IsRefused([Values(-1, 0, 1, 28, 40)] int pin, [Values] bool isOutput)
    {
        Assert.Multiple(() =>
        {
            Assert.That(() => Take(pin, isOutput),
                Throws.TypeOf<ArgumentOutOfRangeException>().With.Property("ParamName").EqualTo("pin"));
            Assert.That(() => Take(2, isOutput), Throws.Nothing);
            Assert.That(() => Take(27, isOutput), Throws.Nothing);
        });
    }

    /// <summary>An input and an output first used at the same moment, from two threads, share one controller.</summary>
    [Test]
    public async Task AnInputAndAnOutput_FirstUsedTogether_ShareOneController()
    {
        int made = 0;
        using var pins = new GpioLines(() =>
        {
            Interlocked.Increment(ref made);

            // Long enough for the other thread to come in too, if anything let it.
            Thread.Sleep(50);
            return new GpioController(_board);
        });
        var sense = new GpioSupplySense(pins, SensePin);
        var setLevel = pins.TakeOutput(HeartbeatPin);

        using var together = new Barrier(2);
        var reading = Task.Run(() => UseTogether(() => sense.IsPowerOn()));
        var writing = Task.Run(() => UseTogether(() => setLevel(PinValue.High)));
        await AssertEndsAsync(Task.WhenAll(reading, writing), "The two never ended.");

        Assert.That(made, Is.EqualTo(1));
        Assert.That(_board.OpenCalls, Is.EquivalentTo(new[] { SensePin, HeartbeatPin }));
        return;

        void UseTogether(Action use)
        {
            together.SignalAndWait(Patience);
            use();
        }
    }

    /// <summary>Once the pins are let go a tap is refused, never quietly dropped, and tells the pin nothing.</summary>
    [Test]
    public void AfterThePinsAreLetGo_AWriteIsRefused_AndTellsThePinNothing()
    {
        var heartbeat = HeartbeatOn(_pins);
        heartbeat.MakeEdge();

        _pins.Dispose();
        int told = _board.Told.Count;

        Assert.Multiple(() =>
        {
            Assert.That(heartbeat.MakeEdge, Throws.TypeOf<ObjectDisposedException>());
            Assert.That(_board.Told, Has.Count.EqualTo(told));
        });
    }

    /// <summary>An output that was high as the pins are let go, as in a tap cut in two, is left low.</summary>
    [Test]
    public void AnOutputLeftHigh_IsSetLow_AsThePinsAreLetGo()
    {
        var setLevel = _pins.TakeOutput(HeartbeatPin);
        setLevel(PinValue.High);

        _pins.Dispose();

        Assert.That(_board.Told, Is.EqualTo(new[] { "8 Low", "8 is Output", "8 High", "8 Low" }));
        Assert.That(_board.Disposals, Is.EqualTo(1));
    }

    /// <summary>Letting go tells an output that was never used nothing, and an input nothing either.</summary>
    [Test]
    public void LettingThePinsGo_TouchesNoPinThatWasNeverOpened()
    {
        _pins.TakeOutput(HeartbeatPin);
        new GpioSupplySense(_pins, SensePin).IsPowerOn();

        _pins.Dispose();

        Assert.That(_board.OpenCalls, Is.EqualTo(new[] { SensePin }));
        Assert.That(_board.Told, Is.EqualTo(new[] { "25 is InputPullDown" }));
        Assert.That(_board.Disposals, Is.EqualTo(1));
    }

    /// <summary>A last write that fails is thrown, and the controller is still let go.</summary>
    [Test]
    public void ALastWriteThatFails_StillLetsTheControllerGo()
    {
        var setLevel = _pins.TakeOutput(HeartbeatPin);
        setLevel(PinValue.High);
        _board.FailTheNext(PinValue.Low);

        Assert.That(_pins.Dispose, Throws.TypeOf<IOException>());
        Assert.That(_board.Disposals, Is.EqualTo(1));
    }

    /// <summary>
    /// A hundred taps on one line, and the first tap on each of a hundred new ones: each is one rise, and no level is
    /// left again within 10 microseconds, the low it opens with and the one it ends on included.
    /// </summary>
    /// <remarks>
    /// It runs on the machine's own clock. A busy machine can only make a wait longer, so the least is asked of every
    /// one, and the most only of the middle one of a hundred.
    /// </remarks>
    [TestCase(1)]
    [TestCase(Taps)]
    public void NoTwoChangesOfTheHeartbeat_AreCloserThanTenMicroseconds(int lines)
    {
        var highs = new List<TimeSpan>();
        var restsAfter = new List<TimeSpan>();
        for (int line = 0; line < lines; line++)
        {
            var (board, cameBackAt) = TapOnANewLine(Taps / lines);
            var changes = board.Writes.Where(write => write.IsChange).ToArray();
            Assert.That(changes.Select(change => change.Level),
                Is.EqualTo(cameBackAt.SelectMany(_ => new[] { PinValue.High, PinValue.Low }).Prepend(PinValue.Low)));

            var gaps = changes.Zip(changes.Skip(1), (change, next) => change.LeftAloneUntil(next.BeganAt)).ToArray();
            Assert.That(gaps, Has.All.GreaterThanOrEqualTo(ShortestTapLevel), "between two changes");
            highs.AddRange(gaps.Where((_, gap) => gap % 2 == 1));
            restsAfter.AddRange(cameBackAt.Select((moment, tap) => changes[2 * tap + 2].LeftAloneUntil(moment)));
        }

        Assert.That(restsAfter, Has.All.GreaterThanOrEqualTo(ShortestTapLevel), "from a tap's low to its return");
        Assert.That(MiddleOf(highs), Is.LessThan(FarTooLong), "the middle one of the highs");
        Assert.That(MiddleOf(restsAfter), Is.LessThan(FarTooLong), "the middle one of the waits after the low");
    }

    /// <summary>After a line's first tap, one tap writes high and then low, and nothing else.</summary>
    [Test]
    public void EachTapAfterTheFirst_WritesHighThenLowAndNothingElse()
    {
        var heartbeat = HeartbeatOn(_pins);
        heartbeat.MakeEdge();
        int told = _board.Told.Count;

        for (int tap = 1; tap < Taps; tap++) heartbeat.MakeEdge();

        Assert.That(_board.Told.Skip(told),
            Is.EqualTo(Enumerable.Repeat(new[] { "8 High", "8 Low" }, Taps - 1).SelectMany(tap => tap)));
    }

    /// <summary>
    /// A tap whose rise or fall couldn't be written throws and doesn't count. The next one starts from a low of its
    /// own, held as long as any, so it still makes one rise.
    /// </summary>
    [Test]
    public void ATapWhoseWriteFailed_DoesNotCount_AndTheNextStartsFromLow([Values] bool atTheRise)
    {
        var heartbeat = HeartbeatOn(_pins);
        heartbeat.MakeEdge();
        _board.FailTheNext(atTheRise ? PinValue.High : PinValue.Low);
        Assert.That(heartbeat.MakeEdge, Throws.TypeOf<IOException>());
        int told = _board.Told.Count, written = _board.Writes.Count;

        heartbeat.MakeEdge();

        Assert.That(_board.Told.Skip(told), Is.EqualTo(new[] { "8 Low", "8 High", "8 Low" }));
        var tap = _board.Writes.Skip(written).ToArray();
        Assert.That(tap[1].IsChange, Is.True, "the rise");
        Assert.That(tap[0].LeftAloneUntil(tap[1].BeganAt), Is.GreaterThanOrEqualTo(ShortestTapLevel));
    }

    /// <summary>
    /// A read that hangs holds the letting go only for its bound, and every edge asked for from its start is refused.
    /// The controller is let go once, as soon as the read has ended, and never under it.
    /// </summary>
    [Test]
    public async Task LettingThePinsGo_WhileAReadHangs_ComesBackAtItsBound()
    {
        var bound = TimeSpan.FromSeconds(1);
        var pins = new GpioLines(() => new GpioController(_board), bound);
        _board.HoldReadsOf(HeatSensorPin);
        var heatSensor = pins.TakeLine(HeatSensorPin);
        var heartbeat = HeartbeatOn(pins);
        var reading = Task.Run(heatSensor.Read);
        await AssertEndsAsync(_board.ReadIsHeld, "The read never began.");

        long since = Stopwatch.GetTimestamp();
        var lettingGo = Task.Run(pins.Dispose);
        var refusedAfter = TapUntilRefused(heartbeat, since);
        await Task.WhenAny(lettingGo, Task.Delay(Patience));
        bool cameBack = lettingGo.IsCompletedSuccessfully;
        var whileItHangs = (reading.IsCompleted, _board.Disposals);
        _board.LetReadsGoOn();

        Assert.That(refusedAfter, Is.LessThan(bound), "how long edges were still made");
        Assert.That(cameBack, Is.True, "It waited for the read.");
        Assert.That(whileItHangs, Is.EqualTo((false, 0)));
        await AssertEndsAsync(reading, "The read never ended.");
        Assert.That(() => _board.Disposals,
            Is.EqualTo(1).After(Patience.Seconds).Seconds.PollEvery(1).MilliSeconds);
        pins.Dispose();
        Assert.That(_board.Disposals, Is.EqualTo(1), "let go again");
    }

    /// <summary>Takes this pin as an output, as the heartbeat does, or as an input, as the sense does.</summary>
    private void Take(int pin, bool isOutput)
    {
        if (isOutput) _pins.TakeOutput(pin);
        else _pins.TakeInput(pin, LinePull.Down);
    }

    /// <summary>
    /// Asks for edges until one is refused that told the board nothing, and says how long after this moment that was.
    /// It gives up after its patience.
    /// </summary>
    private TimeSpan TapUntilRefused(IHeartbeatLine heartbeat, long since)
    {
        while (Stopwatch.GetElapsedTime(since) < Patience)
        {
            int told = _board.Told.Count;
            try
            {
                heartbeat.MakeEdge();
            }
            catch (ObjectDisposedException)
            {
                // A tap that was under way as the letting go began is cut, and has told the board something already.
                if (_board.Told.Count == told) return Stopwatch.GetElapsedTime(since);
            }
        }

        return Stopwatch.GetElapsedTime(since);
    }

    /// <summary>Makes this many taps on a new line of a board of its own, and gives when each call came back.</summary>
    private static (FakeGpioDriver Board, long[] CameBackAt) TapOnANewLine(int taps)
    {
        var board = new FakeGpioDriver();
        using var pins = PinsOn(board);
        var heartbeat = HeartbeatOn(pins);
        long[] cameBackAt = new long[taps];
        for (int tap = 0; tap < taps; tap++)
        {
            heartbeat.MakeEdge();
            cameBackAt[tap] = Stopwatch.GetTimestamp();
        }

        return (board, cameBackAt);
    }

    /// <summary>The middle one of these, once they are in order.</summary>
    private static TimeSpan MiddleOf(IReadOnlyCollection<TimeSpan> waits) => waits.Order().ElementAt(waits.Count / 2);

    /// <summary>Waits for this in real time, for a while at most, and holds that it ended.</summary>
    private static async Task AssertEndsAsync(Task task, string otherwise)
    {
        await Task.WhenAny(task, Task.Delay(Patience)).ConfigureAwait(false);
        Assert.That(task.IsCompleted, Is.True, otherwise);
    }

    /// <summary>The heartbeat on its pin, which SPI leaves free.</summary>
    private static GpioHeartbeatLine HeartbeatOn(GpioLines pins) => new(pins, HeartbeatPin, SpiSamples.Off);

    /// <summary>The pins on the library's real controller, over this driver.</summary>
    private static GpioLines PinsOn(FakeGpioDriver board) => new(() => new GpioController(board));
}

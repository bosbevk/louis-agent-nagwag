using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Tests.Board.Heat.Rigs;

namespace Nagwag.Devices.Drivers.Tests.Board.Heat;

/// <summary>
/// How warm the Pi's chip is, asked of the reader over the pretend thermometer and over the kernel's file in a
/// temporary folder: a number such a chip can have, with its own age, or none, and one read at a time.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0001-three-standing-rules.md">decision record 0001: the same tests run against a device and its pretend twin</seealso>
[TestFixture(typeof(PretendPiThermometerRig))]
[TestFixture(typeof(SysfsPiThermometerRig))]
public sealed class PiTemperatureReaderTests<TRig> where TRig : IPiThermometerRig, new()
{
    /// <summary>How long, in real time, a call may take that never comes near it.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan OneTick = TimeSpan.FromTicks(1);

    private FakeTimeProvider _clock = null!;
    private TRig _rig = default!;
    private PiTemperatureReader _reader = null!;

    /// <summary>A reader that has read nothing yet, at 0 s.</summary>
    [SetUp]
    public void FitTheThermometer()
    {
        _clock = new FakeTimeProvider();
        _rig = new TRig();
        _reader = new PiTemperatureReader(_rig.Thermometer, _clock);
    }

    /// <summary>Lets go of a read that still hangs.</summary>
    [TearDown]
    public void LetTheThermometerGo() => _rig.Dispose();

    /// <summary>
    /// A number counts from -20 °C on and under 100, but never 0. Any other is not known, whichever thermometer gave
    /// it, and never told as a cool chip.
    /// </summary>
    [TestCase(-20.001, false)]
    [TestCase(-20, true)]
    [TestCase(-0.108, true)]
    [TestCase(0, false)]
    [TestCase(48.312, true)]
    [TestCase(99.999, true)]
    [TestCase(100, false)]
    [TestCase(250, false)]
    public async Task ANumberNoSuchChipCanHave_IsNotKnown(double celsius, bool isKnown)
    {
        _rig.Show(celsius);

        Assert.That((await ReadAsync())?.Celsius, Is.EqualTo(isKnown ? celsius : null));
    }

    /// <summary>A read that hangs is given up on after 2 s, not sooner and not later.</summary>
    [Test]
    public async Task AReadThatHangs_IsNotKnownAfterTwoSeconds()
    {
        var hang = _rig.HangNextRead();
        var asked = AskAsync();
        await ReachAsync(hang);

        _clock.Advance(TimeSpan.FromSeconds(2) - OneTick);
        await StaysOpenAsync(asked);

        _clock.Advance(OneTick);
        Assert.That(await EndAsync(asked), Is.Null);
    }

    /// <summary>
    /// An answer a tick before its 2 s are over still counts. When the next read hangs, that number stays, as old as
    /// the start of its own read.
    /// </summary>
    [Test]
    public async Task ASlowAnswer_Counts_AndStaysWhenTheNextReadHangs()
    {
        await StartAtFiftyAsync();

        AdvanceTo(10);
        var slow = _rig.HangNextRead();
        var asked = AskAsync();
        await ReachAsync(slow);
        _clock.Advance(TimeSpan.FromSeconds(2) - OneTick);
        _rig.Show(51);
        _rig.LetGo();
        AssertIs(await EndAsync(asked), 51, TimeSpan.FromSeconds(2) - OneTick);

        AdvanceTo(20);
        var hang = _rig.HangNextRead();
        asked = AskAsync();
        await ReachAsync(hang);
        _clock.Advance(TimeSpan.FromSeconds(2));
        AssertIs(await EndAsync(asked), 51, TimeSpan.FromSeconds(12));
    }

    /// <summary>
    /// All who ask while a read is under way share it. One who asks when it is past its 2 s hears so at once, and no
    /// other read begins beside it.
    /// </summary>
    [Test]
    public async Task WhileAReadHangs_NoOtherBegins_AndNobodyWaitsForItAgain()
    {
        var hang = _rig.HangNextRead();
        var first = AskAsync();
        var second = AskAsync();
        await ReachAsync(hang);
        Assert.That(_reader.StartedReads, Is.EqualTo(1), "with two who ask");

        _clock.Advance(TimeSpan.FromSeconds(2));
        Assert.That(await EndAsync(first), Is.Null, "the first");
        Assert.That(await EndAsync(second), Is.Null, "the second");

        // The clock stands still from here on, so an ask that waited for it would never end.
        AdvanceTo(5);
        Assert.That(await ReadAsync(), Is.Null, "the third");
        Assert.That((_reader.StartedReads, _rig.StartedReads), Is.EqualTo((1, 1)), "with three who asked");
    }

    /// <summary>One who gives up ends only their own waiting: the other still gets that read's number.</summary>
    [Test]
    public async Task ACallerWhoGivesUp_LeavesTheReadToTheOther()
    {
        using var givingUp = new CancellationTokenSource();
        var hang = _rig.HangNextRead();
        var first = _reader.ReadAsync(givingUp.Token);
        var second = AskAsync();
        await ReachAsync(hang);

        AdvanceTo(1);
        await givingUp.CancelAsync();
        await Task.WhenAny(first, Task.Delay(Patience));
        Assert.That(first.IsCanceled, Is.True, "the first ends at once");
        await StaysOpenAsync(second);

        AdvanceTo(1.5);
        _rig.LetGo();
        AssertIs(await EndAsync(second), 50, TimeSpan.FromSeconds(1.5));
        Assert.That((_reader.StartedReads, _rig.StartedReads), Is.EqualTo((1, 1)));
    }

    /// <summary>
    /// What a read says after its 2 s is told to nobody, then or later. The number before it stays, and once the late
    /// one is back the next ask has a read of its own.
    /// </summary>
    [Test]
    public async Task ALateAnswer_IsNeverTold()
    {
        await StartAtFiftyAsync();

        AdvanceTo(10);
        var hang = _rig.HangNextRead();
        var asked = AskAsync();
        await ReachAsync(hang);
        AdvanceTo(15);
        AssertIs(await EndAsync(asked), 50, TimeSpan.FromSeconds(15));
        _rig.Show(44);
        _rig.LetGo();
        await HasAnsweredAsync(2);

        AdvanceTo(20);
        _rig.Refuse();
        AssertIs(await ReadAnewAsync(), 50, TimeSpan.FromSeconds(20));

        AdvanceTo(25);
        _rig.Show(76);
        AssertIs(await ReadAnewAsync(), 76, TimeSpan.Zero);
    }

    /// <summary>
    /// A read that refuses or throws gives no number, and never 0. The last good one stands in for it until it is 32 s
    /// old, and a tick later nobody knows.
    /// </summary>
    [Test]
    public async Task AFailedRead_LeavesTheLastNumber_ForThirtyTwoSeconds()
    {
        _rig.Refuse();
        Assert.That(await ReadAsync(), Is.Null, "a refusal, with no number before it");
        _rig.FailReads();
        Assert.That(await ReadAsync(), Is.Null, "a throw, with no number before it");
        await StartAtFiftyAsync();

        _rig.FailReads();
        AdvanceTo(10);
        AssertIs(await ReadAsync(), 50, TimeSpan.FromSeconds(10));
        _rig.Refuse();
        AdvanceTo(32);
        AssertIs(await ReadAsync(), 50, TimeSpan.FromSeconds(32));

        _clock.Advance(OneTick);
        Assert.That(await ReadAsync(), Is.Null, "a tick past 32 s");
    }

    /// <summary>Has 50 °C read at 0 s.</summary>
    private async Task StartAtFiftyAsync()
    {
        _rig.Show(50);
        AssertIs(await ReadAsync(), 50, TimeSpan.Zero);
    }

    /// <summary>Asks as a caller who never gives up does.</summary>
    private Task<PiTemperature?> AskAsync() => _reader.ReadAsync(CancellationToken.None);

    /// <summary>Asks, and waits for the answer with the clock standing still.</summary>
    private Task<PiTemperature?> ReadAsync() => EndAsync(AskAsync());

    /// <summary>
    /// Asks until the answer is from a read of its own, which begins only once the one before has come back whole.
    /// </summary>
    private async Task<PiTemperature?> ReadAnewAsync()
    {
        int before = _reader.StartedReads;
        long since = TimeProvider.System.GetTimestamp();
        var read = await ReadAsync();
        while (_reader.StartedReads == before && TimeProvider.System.GetElapsedTime(since) < Patience)
            read = await ReadAsync();

        Assert.That(_reader.StartedReads, Is.EqualTo(before + 1), "a read of its own");
        return read;
    }

    /// <summary>Moves the clock on to this second of the test.</summary>
    private void AdvanceTo(double second) =>
        _clock.Advance(_clock.Start.AddSeconds(second) - _clock.GetUtcNow());

    /// <summary>This number came, and it is this old now.</summary>
    private void AssertIs(PiTemperature? read, double celsius, TimeSpan age) =>
        Assert.That((read?.Celsius, read?.AgeOn(_clock)), Is.EqualTo(((double?)celsius, (TimeSpan?)age)));

    /// <summary>Waits until the thermometer has come back from this many reads.</summary>
    private async Task HasAnsweredAsync(int reads)
    {
        long since = TimeProvider.System.GetTimestamp();
        while (_rig.AnsweredReads < reads && TimeProvider.System.GetElapsedTime(since) < Patience) await Task.Delay(1);

        Assert.That(_rig.AnsweredReads, Is.EqualTo(reads), "reads that have come back");
    }

    /// <summary>Waits until the read that hangs is in.</summary>
    private static async Task ReachAsync(Task hang)
    {
        await Task.WhenAny(hang, Task.Delay(Patience));
        Assert.That(hang.IsCompleted, Is.True, "The read that hangs was never made.");
    }

    /// <summary>Waits for an ask to end, and says so when it doesn't.</summary>
    private static async Task<PiTemperature?> EndAsync(Task<PiTemperature?> asked)
    {
        await Task.WhenAny(asked, Task.Delay(Patience));
        Assert.That(asked.IsCompleted, Is.True, "The ask never ended.");
        return await asked;
    }

    /// <summary>Gives an ask a moment to end, which it must not.</summary>
    private static async Task StaysOpenAsync(Task asked)
    {
        await Task.WhenAny(asked, Task.Delay(50));
        Assert.That(asked.IsCompleted, Is.False, "The ask ended too soon.");
    }
}

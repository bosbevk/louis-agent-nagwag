using System.Device.I2c;
using Nagwag.Devices.Drivers.Adc.I2c;

namespace Nagwag.Devices.Drivers.Tests.Adc.I2c;

/// <summary>
/// The angle chip is asked for one conversion at a time by the maker's own bytes, and whatever it can't answer for is a
/// failure, never a number.
/// </summary>
public sealed class Ads1115Tests
{
    /// <summary>One poll of the setup register, and the read of the conversion's.</summary>
    private const string Poll = "read 2 from 01", ReadConversion = "read 2 from 00";

    /// <summary>The write that starts a conversion of the first input, and of the second.</summary>
    private const string StartFirst = "write 01C3E3", StartSecond = "write 01D3E3";

    /// <summary>What the first input and the second convert to: 1 V and 2 V.</summary>
    private const ushort OneVolt = 8000, TwoVolts = 16000;

    /// <summary>The most real time a test waits for another thread, far past what any needs.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A real wait in which something that must not happen would have.</summary>
    private static readonly TimeSpan LongEnoughToGoWrong = TimeSpan.FromMilliseconds(200);

    private FakeI2cDevice _device = null!;
    private Ads1115 _chip = null!;
    private int _openings;
    private int _openingsThatFail;

    /// <summary>A chip whose first input gives 1 V and its second 2 V, ready on the first poll.</summary>
    [SetUp]
    public void FitTheChip()
    {
        _device = new FakeI2cDevice();
        _device.SetCode(0, OneVolt);
        _device.SetCode(1, TwoVolts);
        _openings = 0;
        _openingsThatFail = 0;
        _chip = new Ads1115(Open);
    }

    /// <summary>Lets the chip go.</summary>
    [TearDown]
    public void LetTheChipGo()
    {
        _chip.Dispose();
        _device.Dispose();
    }

    /// <summary>How the end of a conversion can go unseen while the chip carries on with it, or never had it.</summary>
    public enum Unseen
    {
        /// <summary>The write that starts it fails, though the chip took it.</summary>
        WriteTakenThenFailed,

        /// <summary>The write that starts it fails, and the chip never got it.</summary>
        WriteLost,

        /// <summary>The look at whether it is done fails.</summary>
        LookFailed,

        /// <summary>It isn't done at any of the three polls.</summary>
        PollsRanOut
    }

    /// <summary>
    /// A reading writes the maker's bytes for its input, polls until the chip says it is done, reads the answer, and
    /// looks once more that the chip is still the one it set up.
    /// </summary>
    [TestCase(AdcChannel.Ain0, "write 01C3E3")]
    [TestCase(AdcChannel.Ain1, "write 01D3E3")]
    [TestCase(AdcChannel.Ain2, "write 01E3E3")]
    [TestCase(AdcChannel.Ain3, "write 01F3E3")]
    public async Task AReading_WritesTheMakersBytes_AndPollsUntilTheChipIsDone(AdcChannel channel, string start)
    {
        _device.SetCode((int)channel, 12000);
        _device.PollsWhileConverting = 2;

        double volts = await VoltsAsync(channel);

        Assert.That(volts, Is.EqualTo(1.5).Within(1e-9));
        Assert.That(_device.Calls, Is.EqualTo(new[] { start, Poll, Poll, Poll, ReadConversion, Poll }));
    }

    /// <summary>A chip already done at the first poll is read at once.</summary>
    [Test]
    public async Task AChipReadyOnItsFirstPoll_IsReadAtOnce()
    {
        double volts = await VoltsAsync(AdcChannel.Ain0);

        Assert.That(volts, Is.EqualTo(1.0).Within(1e-9));
        Assert.That(_device.Calls, Is.EqualTo(ReadOf(StartFirst)));
    }

    /// <summary>
    /// After a conversion nobody saw end, the next reader gets its own wire's volts and never the old one's: it
    /// converts twice and takes only the second answer. The read after that converts once again.
    /// </summary>
    [TestCase(Unseen.WriteTakenThenFailed, new[] { StartFirst })]
    [TestCase(Unseen.WriteLost, new[] { StartFirst })]
    [TestCase(Unseen.LookFailed, new[] { StartFirst, Poll })]
    [TestCase(Unseen.PollsRanOut, new[] { StartFirst, Poll, Poll, Poll })]
    public async Task AConversionNobodySawEnd_NeverGivesItsWireToTheNextReader(Unseen how, string[] failedRead)
    {
        string[] untilTheSecond = [.. failedRead, StartSecond, Poll, .. ReadOf(StartSecond)];
        FailTheNextRead(how);
        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.TypeOf<IOException>());
        LetReadsWorkAgain();

        double second = await VoltsAsync(AdcChannel.Ain1);
        string[] callsSoFar = [.. _device.Calls];
        double third = await VoltsAsync(AdcChannel.Ain0);

        Assert.That(second, Is.EqualTo(2.0).Within(1e-9));
        Assert.That(callsSoFar, Is.EqualTo(untilTheSecond));
        Assert.That(third, Is.EqualTo(1.0).Within(1e-9));
        Assert.That(_device.Calls.Skip(callsSoFar.Length), Is.EqualTo(ReadOf(StartFirst)));
    }

    /// <summary>
    /// A chip that loses its power between saying it is done and giving its answer has cleared that answer, which would
    /// read as 0 V. The last look finds it, and the next read is good.
    /// </summary>
    [Test]
    public async Task AChipThatResetItselfBeforeItsAnswerWasRead_IsUnreadable()
    {
        _device.ResetsOnceDone = true;

        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.TypeOf<IOException>());
        Assert.That(_device.Calls, Is.EqualTo(ReadOf(StartFirst)));

        Assert.That(await VoltsAsync(AdcChannel.Ain0), Is.EqualTo(1.0).Within(1e-9));
    }

    /// <summary>A chip that is never done is unreadable after three polls, and its old answer isn't read.</summary>
    [Test]
    public void AChipThatIsNeverDone_IsUnreadableAfterThreePolls()
    {
        _device.PollsWhileConverting = int.MaxValue;

        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.TypeOf<IOException>());
        Assert.That(_device.Calls, Is.EqualTo(new[] { StartFirst, Poll, Poll, Poll }));
    }

    /// <summary>
    /// The bus's own failure is passed on, from a write or a read, and once it is over the next reading is good again.
    /// </summary>
    [Test]
    public async Task ABusThatFails_IsPassedOn_AndReadingsResume([Values] bool atTheWrite)
    {
        var failure = new IOException();
        if (atTheWrite) _device.WriteFailure = failure;
        else _device.ReadFailure = failure;

        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.Exception.SameAs(failure));
        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.Exception.SameAs(failure));

        _device.WriteFailure = _device.ReadFailure = null;

        Assert.That(await VoltsAsync(AdcChannel.Ain0), Is.EqualTo(1.0).Within(1e-9));
    }

    /// <summary>
    /// A chip that has forgotten its setup, or holds another input, range or mode than it was given, is unreadable: its
    /// answer would be of something else.
    /// </summary>
    [TestCase((ushort)0x8583, TestName = "AChipThatResetItself_IsUnreadable")]
    [TestCase((ushort)0xD3E3, TestName = "AChipOnAnotherInput_IsUnreadable")]
    [TestCase((ushort)0xC5E3, TestName = "AChipOnAnotherRange_IsUnreadable")]
    [TestCase((ushort)0xC2E3, TestName = "AChipThatRunsOnAndOn_IsUnreadable")]
    public void AChipWithAnotherSetup_IsUnreadable(ushort setup)
    {
        _device.OtherSetup = setup;

        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.TypeOf<IOException>());
        Assert.That(_device.Calls, Has.No.Member(ReadConversion));
    }

    /// <summary>The two codes the chip clips at say only that the wire is past its range, never its volts.</summary>
    [TestCase((ushort)0x7FFF)]
    [TestCase((ushort)0x8000)]
    public void ACodeTheChipClipsAt_IsUnreadable(ushort code)
    {
        _device.SetCode(0, code);

        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.TypeOf<IOException>());
    }

    /// <summary>
    /// Any volts the chip can read come back, whatever a motor would make of them: a cut switch wire's, a grounded
    /// wire's a step below nothing, and the last code at each end.
    /// </summary>
    [TestCase((ushort)27760, 3.47)]
    [TestCase((ushort)27120, 3.39)]
    [TestCase((ushort)0, 0)]
    [TestCase((ushort)0xFFFF, -0.000125)]
    [TestCase((ushort)0x7FFE, 4.09575)]
    [TestCase((ushort)0x8001, -4.095875)]
    public async Task TheChipRefusesNoVolts_ItCanRead(ushort code, double volts)
    {
        _device.SetCode(2, code);

        Assert.That(await VoltsAsync(AdcChannel.Ain2), Is.EqualTo(volts).Within(1e-9));
    }

    /// <summary>
    /// Two inputs read at once take turns: the second never writes while the first's conversion runs, though it is held
    /// open for it to break in, and each gets its own wire's volts.
    /// </summary>
    [Test]
    public async Task TwoChannelsReadAtOnce_NeverInterleaveTheirConversions()
    {
        _device.HoldTheNextPoll(LongEnoughToGoWrong);

        var first = _chip.Input(AdcChannel.Ain0).ReadVoltsAsync(CancellationToken.None);
        var second = _chip.Input(AdcChannel.Ain1).ReadVoltsAsync(CancellationToken.None);
        double[] volts = await Task.WhenAll(first, second).WaitAsync(Patience);

        Assert.That(volts, Is.EqualTo(new[] { 1.0, 2.0 }).Within(1e-9));
        Assert.That(_device.Calls, Is.EqualTo(ReadOf(StartFirst).Concat(ReadOf(StartSecond))));
    }

    /// <summary>
    /// A conversion that hangs keeps the chip, even once its own caller has given up: the next read writes nothing and
    /// ends when its caller gives up too. Once the hung one returns, the chip is read again.
    /// </summary>
    [Test]
    public async Task AConversionThatHangs_HoldsTheChipUntilItReturns()
    {
        using var givingUp = new CancellationTokenSource();
        var (hung, poll) = await HangAReadAsync(givingUp.Token);
        await givingUp.CancelAsync();

        using var second = new CancellationTokenSource();
        var queued = _chip.Input(AdcChannel.Ain1).ReadVoltsAsync(second.Token);
        await Task.Delay(LongEnoughToGoWrong);
        var callsWhileItHung = _device.Calls;
        bool endedEarly = queued.IsCompleted;
        await second.CancelAsync();

        Assert.That(endedEarly, Is.False);
        Assert.That(() => queued.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(callsWhileItHung, Is.EqualTo(new[] { StartFirst, Poll }));

        poll.LetGo();

        Assert.That(await hung.WaitAsync(Patience), Is.EqualTo(1.0).Within(1e-9));
        Assert.That(await VoltsAsync(AdcChannel.Ain1), Is.EqualTo(2.0).Within(1e-9));
        Assert.That(_device.Calls, Is.EqualTo(ReadOf(StartFirst).Concat(ReadOf(StartSecond))));
    }

    /// <summary>The caller has its thread back, with a read to wait for, while the bus is still stuck.</summary>
    [Test]
    public async Task AConversionRunsOffItsCallersThread()
    {
        var poll = _device.HoldTheNextPoll(Patience);

        // The caller asks on a thread of its own, so one that is held up fails the test and doesn't hang it.
        Task<double>? read = null;
        var asking = Task.Run(() => { read = _chip.Input(AdcChannel.Ain0).ReadVoltsAsync(CancellationToken.None); });
        await UntilHeldAsync(poll);
        await Task.WhenAny(asking, Task.Delay(LongEnoughToGoWrong));
        bool callerIsFree = asking.IsCompleted;
        bool stillReading = read is { IsCompleted: false };
        poll.LetGo();
        await asking.WaitAsync(Patience);

        Assert.That(callerIsFree, Is.True, "the caller's thread was held by the bus");
        Assert.That(stillReading, Is.True, "the read ended while the bus was stuck");
        Assert.That(await read!.WaitAsync(Patience), Is.EqualTo(1.0).Within(1e-9));
    }

    /// <summary>A read its caller has already given up on opens and asks nothing.</summary>
    [Test]
    public void AReadAlreadyGivenUpOn_ReachesNothing()
    {
        var read = _chip.Input(AdcChannel.Ain0).ReadVoltsAsync(new CancellationToken(canceled: true));

        Assert.That(() => read.WaitAsync(Patience), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(_openings, Is.Zero);
    }

    /// <summary>
    /// Letting the chip go while a conversion hangs returns at once and closes nothing under it. A read after that is
    /// refused, and so is one that was waiting its turn, which never reaches the chip.
    /// </summary>
    [Test]
    public async Task Disposing_WhileAConversionHangs_ReturnsAtOnce_AndClosesNothing()
    {
        var (hung, poll) = await HangAReadAsync(CancellationToken.None);
        var queued = _chip.Input(AdcChannel.Ain1).ReadVoltsAsync(CancellationToken.None);

        var letting = Task.Run(_chip.Dispose);
        await Task.WhenAny(letting, Task.Delay(Patience / 2));
        bool returned = letting.IsCompletedSuccessfully;
        int closings = _device.Closings;
        var after = _chip.Input(AdcChannel.Ain1).ReadVoltsAsync(CancellationToken.None);
        bool refusedAtOnce = after.IsFaulted;
        poll.LetGo();

        Assert.That(returned, Is.True, "letting the chip go waited for the hung conversion");
        Assert.That(closings, Is.Zero);
        Assert.That(refusedAtOnce, Is.True, "a read after the chip was let go waited for it");
        Assert.That(() => after, Throws.TypeOf<ObjectDisposedException>());
        Assert.That(await hung.WaitAsync(Patience), Is.EqualTo(1.0).Within(1e-9));
        Assert.That(() => queued.WaitAsync(Patience), Throws.TypeOf<ObjectDisposedException>());
        Assert.That(_device.Calls, Is.EqualTo(ReadOf(StartFirst)));
    }

    /// <summary>A chip nobody is reading closes its bus as it is let go, once however often it is asked.</summary>
    [Test]
    public async Task LettingAnIdleChipGo_ClosesItsBusOnce()
    {
        await VoltsAsync(AdcChannel.Ain0);

        _chip.Dispose();
        _chip.Dispose();

        Assert.That(_device.Closings, Is.EqualTo(1));
        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.TypeOf<ObjectDisposedException>());
        Assert.That(_openings, Is.EqualTo(1));
    }

    /// <summary>
    /// The bus is opened by the first read, not with the chip. One that can't be opened fails that read alone, the next
    /// one tries again, and once it is open it serves every input.
    /// </summary>
    [Test]
    public async Task ABusThatCantBeOpened_FailsThatRead_AndTheNextOneTriesAgain()
    {
        _openingsThatFail = 2;
        var (first, second) = (_chip.Input(AdcChannel.Ain0), _chip.Input(AdcChannel.Ain1));

        Assert.That(_openings, Is.Zero, "the bus was opened before anyone read");
        Assert.That(() => first.ReadVoltsAsync(CancellationToken.None).WaitAsync(Patience),
            Throws.TypeOf<IOException>());
        Assert.That(() => second.ReadVoltsAsync(CancellationToken.None).WaitAsync(Patience),
            Throws.TypeOf<IOException>());
        Assert.That(_openings, Is.EqualTo(2));

        Assert.That(await first.ReadVoltsAsync(CancellationToken.None).WaitAsync(Patience),
            Is.EqualTo(1.0).Within(1e-9));
        Assert.That(await second.ReadVoltsAsync(CancellationToken.None).WaitAsync(Patience),
            Is.EqualTo(2.0).Within(1e-9));
        Assert.That(await first.ReadVoltsAsync(CancellationToken.None).WaitAsync(Patience),
            Is.EqualTo(1.0).Within(1e-9));
        Assert.That(_openings, Is.EqualTo(3));
    }

    /// <summary>A chip let go before anyone read it has opened nothing, and a read after that opens nothing.</summary>
    [Test]
    public void AChipLetGoUnread_OpensNothing()
    {
        _chip.Dispose();

        Assert.That(() => VoltsAsync(AdcChannel.Ain0), Throws.TypeOf<ObjectDisposedException>());
        Assert.That(_openings, Is.Zero);
    }

    /// <summary>
    /// The chip on the board's own bus is made from two numbers and opens nothing, so it can be made on any machine.
    /// </summary>
    [Test]
    public void TheBoardsChip_IsMadeWithNoBoard()
    {
        Assert.That(() =>
        {
            using var chip = Ads1115.Create(busId: 1, address: 0x48);
            chip.Input(AdcChannel.Ain0);
        }, Throws.Nothing);
    }

    /// <summary>An input the chip doesn't have is refused, before it can be read as another.</summary>
    [Test]
    public void AnInputTheChipDoesntHave_IsRefused([Values(-1, 4)] int channel) =>
        Assert.That(() => _chip.Input((AdcChannel)channel), Throws.TypeOf<ArgumentOutOfRangeException>());

    /// <summary>Opens the fake's bus, or fails as a board with none does.</summary>
    private I2cDevice Open()
    {
        _openings++;
        return _openingsThatFail-- > 0 ? throw new IOException() : _device;
    }

    /// <summary>Every call of one good read that begins with this start, of a chip done at the first poll.</summary>
    private static string[] ReadOf(string start) => [start, Poll, ReadConversion, Poll];

    /// <summary>Makes the next conversion end with nobody seeing it, in this way.</summary>
    private void FailTheNextRead(Unseen how)
    {
        _device.TakesAWriteThatFails = how == Unseen.WriteTakenThenFailed;
        if (how is Unseen.WriteTakenThenFailed or Unseen.WriteLost) _device.WriteFailure = new IOException();
        if (how == Unseen.LookFailed) _device.ReadFailure = new IOException();
        // Three polls find it busy, so only a fourth, the next reader's first, would see it done.
        if (how == Unseen.PollsRanOut) _device.PollsWhileConverting = 3;
    }

    /// <summary>Ends whatever made a read fail. A conversion the chip has started goes on.</summary>
    private void LetReadsWorkAgain()
    {
        _device.WriteFailure = _device.ReadFailure = null;
        _device.PollsWhileConverting = 0;
    }

    /// <summary>One reading of this input, with nobody giving up on it.</summary>
    private Task<double> VoltsAsync(AdcChannel channel) =>
        _chip.Input(channel).ReadVoltsAsync(CancellationToken.None).WaitAsync(Patience);

    /// <summary>A read of the first input whose poll never comes back until the test lets it go.</summary>
    private async Task<(Task<double> Read, FakeI2cDevice.HeldPoll Poll)> HangAReadAsync(CancellationToken token)
    {
        // Held far longer than any wait of the tests, so whatever ends meanwhile didn't wait for the bus.
        var poll = _device.HoldTheNextPoll(Patience * 6);
        var read = _chip.Input(AdcChannel.Ain0).ReadVoltsAsync(token);
        await UntilHeldAsync(poll);

        return (read, poll);
    }

    /// <summary>Waits for the chip's reader to be held at this poll.</summary>
    private static async Task UntilHeldAsync(FakeI2cDevice.HeldPoll poll)
    {
        await Task.WhenAny(poll.Reached, Task.Delay(Patience));

        Assert.That(poll.Reached.IsCompleted, Is.True, "the chip was never polled");
    }
}

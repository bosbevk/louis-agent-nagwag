using System.Device.Pwm;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Hardware.Pwm;

namespace Nagwag.Devices.Drivers.Tests.Motors.Hardware.Pwm;

/// <summary>
/// A motor's pulse starts only when it is asked for, and at the length asked for, and a stop counts only once the
/// kernel's own switch has been read as off.
/// </summary>
public sealed class PwmPulseOutputTests
{
    /// <summary>The pulse for the angle just read, and another; 1,500 µs of each 20 ms is 0.075 of it.</summary>
    private static readonly PulseWidth JustRead = new(1500), Another = new(700);

    /// <summary>The most real time a test waits for another thread, far past what any needs.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>A real wait in which something that must not happen would have.</summary>
    private static readonly TimeSpan LongEnoughToGoWrong = TimeSpan.FromMilliseconds(200);

    private List<string> _log = null!;
    private FakePwmEnable _enable = null!;
    private PwmPulseOutput _pulse = null!;
    private Action _whileMaking = null!;
    private Action _whileLettingGo = null!;

    /// <summary>A pulse that is off, with the log its channel and its switch share.</summary>
    [SetUp]
    public void FitThePulse()
    {
        _log = [];
        _enable = new FakePwmEnable(_log);
        _whileMaking = _whileLettingGo = () => { };
        _pulse = new PwmPulseOutput(MakeChannel, _enable, longestLettingGo: Patience);
    }

    /// <summary>Lets the pulse go.</summary>
    [TearDown]
    public void LetThePulseGo() => _pulse.Dispose();

    /// <summary>
    /// The channel is made by the first request and never before, already at the pulse for the angle just read, and
    /// only then started.
    /// </summary>
    [Test]
    public void APulse_StartsOnlyWhenAsked_AtTheWidthForTheAngleJustRead()
    {
        _pulse.StopPulse();
        string[] beforeTheRequest = [.. _log];
        _log.Clear();

        _pulse.SendPulse(JustRead);

        Assert.That(beforeTheRequest, Is.EqualTo(new[] { "read off" }));
        Assert.That(_log, Is.EqualTo(new[] { "read off", "made at 50 a second, 0.075 on", "started" }));
    }

    /// <summary>
    /// A pulse a dead program left on is stopped, and read as off, before a first request makes its channel: making one
    /// changes the pulse at once, on or off.
    /// </summary>
    [Test]
    public void AnOldPulseLeftOn_IsReadAsOff_BeforeTheFirstPulseIsMade()
    {
        _enable.On = true;

        _pulse.SendPulse(JustRead);

        Assert.That(_log,
            Is.EqualTo(new[] { "read on", "turned off", "read off", "made at 50 a second, 0.075 on", "started" }));
    }

    /// <summary>An old pulse that won't go off fails the first request, and no new one is made over it.</summary>
    [Test]
    public void AnOldPulseThatWontGoOff_KeepsTheFirstPulseFromBeingMade()
    {
        _enable.On = true;
        _enable.StuckOn = true;

        Assert.That(() => _pulse.SendPulse(JustRead), Throws.TypeOf<IOException>());
        Assert.That(_log, Is.EqualTo(new[] { "read on", "turned off", "read on" }));
    }

    /// <summary>
    /// With nothing running a stop reads the switch once and does no more, since making a channel to stop one would set
    /// its period and its duty.
    /// </summary>
    [Test]
    public void AStop_WithNothingRunning_Succeeds_AndSetsNoPeriodOrDuty()
    {
        _pulse.StopPulse();

        Assert.That(_log, Is.EqualTo(new[] { "read off" }));
    }

    /// <summary>A stop the switch doesn't show fails, and one it shows after all succeeds.</summary>
    [Test]
    public void AStop_WhoseEnableStillReadsOn_Fails()
    {
        _enable.On = true;
        _enable.StuckOn = true;
        Assert.That(() => _pulse.StopPulse(), Throws.TypeOf<IOException>());

        _enable.StuckOn = false;
        Assert.That(() => _pulse.StopPulse(), Throws.Nothing);

        Assert.That(_log,
            Is.EqualTo(new[] { "read on", "turned off", "read on", "read on", "turned off", "read off" }));
    }

    /// <summary>A switch that can't be read is never taken for off.</summary>
    [Test]
    public void AStop_WhoseEnableCantBeRead_Fails()
    {
        _enable.ReadFailure = new IOException();

        Assert.That(() => _pulse.StopPulse(), Throws.TypeOf<IOException>());
        Assert.That(_log, Is.EqualTo(new[] { "read nothing" }));
    }

    /// <summary>
    /// After a stop the next pulse is set before it starts, on the channel already made, so the motor never sees the
    /// old one again.
    /// </summary>
    [Test]
    public void AStopAfterAPulse_IsReadBack_AndTheNextPulseSetsItsDutyFirst()
    {
        _pulse.SendPulse(JustRead);
        _log.Clear();

        _pulse.StopPulse();
        _pulse.SendPulse(Another);

        Assert.That(_log,
            Is.EqualTo(new[] { "read on", "turned off", "read off", "set to 0.035 on", "started" }));
    }

    /// <summary>Letting the pulse go lets its channel go, once, and touches nothing when none was made.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public void LettingThePulseGo_LetsItsChannelGo_Once(bool wasMade)
    {
        if (wasMade) _pulse.SendPulse(JustRead);
        _log.Clear();

        _pulse.Dispose();
        _pulse.Dispose();

        Assert.That(_log, Is.EqualTo(wasMade ? new[] { "let go" } : []));
    }

    /// <summary>Once it is let go no pulse starts again, and a late stop is still made and read back.</summary>
    [Test]
    public void AfterItIsLetGo_NoPulseStarts_AndAStopStillWorks()
    {
        _pulse.SendPulse(JustRead);
        _pulse.Dispose();
        _log.Clear();

        Assert.That(() => _pulse.SendPulse(Another), Throws.TypeOf<ObjectDisposedException>());
        Assert.That(_log, Is.Empty);

        _enable.On = true;
        _pulse.StopPulse();
        Assert.That(_log, Is.EqualTo(new[] { "read on", "turned off", "read off" }));
    }

    /// <summary>
    /// A pulse let go in the middle of being set waits for it and then stops it, so none is left on with nobody to stop
    /// it.
    /// </summary>
    [Test]
    public async Task LettingItGo_WhileAPulseIsBeingSet_LeavesNoPulseOn()
    {
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var goOn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _whileMaking = () =>
        {
            reached.SetResult();
            goOn.Task.Wait(Patience);
        };

        var setting = Task.Run(() => _pulse.SendPulse(JustRead));
        await Task.WhenAny(reached.Task, Task.Delay(Patience));
        Assert.That(reached.Task.IsCompleted, Is.True, "The pulse was never set.");
        var lettingGo = Task.Run(_pulse.Dispose);
        // Nothing should end here. A letting go that didn't wait would.
        await Task.WhenAny(lettingGo, Task.Delay(LongEnoughToGoWrong));
        bool wentAhead = lettingGo.IsCompleted;
        goOn.SetResult();
        await Task.WhenAll(setting, lettingGo);

        Assert.That(wentAhead, Is.False);
        Assert.That(_log, Is.EqualTo(new[] { "read off", "made at 50 a second, 0.075 on", "started", "let go" }));
        Assert.That(_enable.On, Is.False);
    }

    /// <summary>
    /// A kernel that hangs, as the channel is made or as it is let go, holds the letting go only for its bound. No
    /// pulse starts after that, and once the kernel answers the pulse still ends off.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task LettingAPulseGo_WhileTheKernelHangs_ComesBackAtItsBound(bool whileMaking)
    {
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var goOn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Action hang = () =>
        {
            reached.TrySetResult();
            goOn.Task.Wait(Patience);
        };
        if (whileMaking) _whileMaking = hang;
        else _whileLettingGo = hang;
        _pulse = new PwmPulseOutput(MakeChannel, _enable, longestLettingGo: TimeSpan.FromMilliseconds(50));

        // Either the pulse hangs as it is first set, or it runs well and hangs as it is let go.
        var setting = Task.Run(() => _pulse.SendPulse(JustRead));
        await Task.WhenAny(whileMaking ? reached.Task : setting, Task.Delay(Patience));
        var lettingGo = Task.Run(_pulse.Dispose);
        await Task.WhenAny(Task.WhenAll(reached.Task, lettingGo), Task.Delay(LongEnoughToGoWrong * 5));
        bool cameBack = lettingGo.IsCompletedSuccessfully;
        var late = Task.Run(() => _pulse.SendPulse(Another));
        goOn.SetResult();

        Assert.That(reached.Task.IsCompleted, Is.True, "The kernel was never asked.");
        Assert.That(cameBack, Is.True, "It waited for the kernel.");
        Assert.That(() => late.WaitAsync(Patience), Throws.TypeOf<ObjectDisposedException>());
        await setting.WaitAsync(Patience);
        await UntilLetGoAsync();
        Assert.That(_log, Has.Exactly(1).EqualTo("let go"));
        Assert.That(_enable.On, Is.False);
    }

    /// <summary>A letting go that fails in time gives the kernel's own failure.</summary>
    [Test]
    public void LettingAPulseGo_ThatFails_GivesTheKernelsOwnFailure()
    {
        var failure = new IOException();
        _whileLettingGo = () => throw failure;
        _pulse.SendPulse(JustRead);

        Assert.That(_pulse.Dispose, Throws.Exception.SameAs(failure));

        // The test's own letting go then works.
        _whileLettingGo = () => { };
    }

    /// <summary>
    /// The one made from numbers touches nothing until it is asked, and then looks for its own chip in the kernel's
    /// folder. No board has a chip with this number, so it fails there, on any machine.
    /// </summary>
    [Test]
    public void TheRealOne_LooksForItsOwnChip_OnlyWhenAsked()
    {
        using var real = PwmPulseOutput.Create(987654, 1);

        Assert.That(() => real.StopPulse(),
            Throws.TypeOf<DirectoryNotFoundException>().With.Message.Contains("pwmchip987654"));
    }

    /// <summary>The library's channel, on the same switch and in the same log.</summary>
    private PwmChannel MakeChannel(int frequency, double dutyCycle)
    {
        var channel =
            new FakePwmChannel(_log, _enable, frequency, dutyCycle) { WhileLettingGo = () => _whileLettingGo() };
        _whileMaking();
        return channel;
    }

    /// <summary>Waits until the channel was let go and its switch is off, for a while at most.</summary>
    private async Task UntilLetGoAsync()
    {
        long since = TimeProvider.System.GetTimestamp();
        while ((!_log.Contains("let go") || _enable.On) && TimeProvider.System.GetElapsedTime(since) < Patience)
            await Task.Delay(1);
    }
}

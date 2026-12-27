using System.Collections.Concurrent;
using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;
using Nagwag.Devices.Drivers.Camera.Heat.Watch;
using Nagwag.Devices.Drivers.Tests.Clocks;
using Nagwag.Devices.Emulators.Board;
using Nagwag.Devices.Emulators.Camera.Heat;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Watch;

/// <summary>
/// The heat watch over the pretend thermometer and the pretend switch, on a clock the test moves. Whoever started it
/// tells the camera's heat of each look, as the camera's driver does.
/// </summary>
internal sealed class WatchBench
{
    /// <summary>How far apart two rounds begin.</summary>
    public static readonly TimeSpan Round = TimeSpan.FromSeconds(10);

    /// <summary>The smallest step of the clock.</summary>
    public static readonly TimeSpan OneTick = TimeSpan.FromTicks(1);

    /// <summary>How long real time is given for what the test has already decided to happen.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly ConcurrentQueue<CameraPowerStatus> _looks = [];
    private readonly ConcurrentBag<HungCall> _hung = [];
    private readonly TaskCompletionSource _heldLook = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _lookLetGo = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly long _madeAt;
    private volatile bool _holdsLooks;

    /// <summary>A watch that hasn't started, at 0 seconds.</summary>
    public WatchBench()
    {
        _madeAt = Clock.GetTimestamp();
        Heat = new CameraHeat(HeatLimits.Highest, Clock);
        Watch = new HeatWatch(Heat, new PiTemperatureReader(Pi, Clock), Power, Clock);
    }

    /// <summary>The clock everything here is on.</summary>
    public SteppedClock Clock { get; } = new();

    /// <summary>The thermometer in the Pi's chip, which says 50 °C until the test shows it another.</summary>
    public PretendPiThermometer Pi { get; } = new();

    /// <summary>The switch of the camera's power, which is off until the test shows it otherwise.</summary>
    public PretendCameraPower Power { get; } = new();

    /// <summary>What the watch and the photos tell.</summary>
    public CameraHeat Heat { get; }

    /// <summary>The watch under test.</summary>
    public HeatWatch Watch { get; }

    /// <summary>What each look handed on so far found, in order.</summary>
    public CameraPowerStatus[] Looks => [.. _looks];

    /// <summary>Whether whoever takes the looks throws instead.</summary>
    public bool FailsLooks { get; set; }

    /// <summary>Whether whoever takes the looks passes them on to the camera's heat.</summary>
    public bool TellsTheHeat { get; set; } = true;

    /// <summary>How long the test has run, by its clock.</summary>
    public TimeSpan Now => Clock.GetElapsedTime(_madeAt);

    /// <summary>When the last round ended, or none before that.</summary>
    public TimeSpan? LastRoundEnded =>
        Heat.LastRoundEndedAt is { } at ? Clock.GetElapsedTime(_madeAt, at) : null;

    /// <summary>Starts the watch, and waits for its first round to end.</summary>
    public async Task StartAsync()
    {
        Watch.Start(TakeLook);
        await AssertRoundEndedAsync();
    }

    /// <summary>Takes one look, as whoever started the watch does.</summary>
    public void TakeLook(CameraLook look, CameraPowerStatus power)
    {
        _looks.Enqueue(power);
        if (_holdsLooks)
        {
            _heldLook.TrySetResult();
            _lookLetGo.Task.Wait();
        }

        if (FailsLooks) throw new IOException();
        if (TellsTheHeat) Heat.TakeLook(look, power, holdsAChild: false);
    }

    /// <summary>Moves the clock to when the next round begins, and waits for that round to end.</summary>
    public async Task RunRoundAsync()
    {
        MoveToTheNextRound();
        await AssertRoundEndedAsync();
    }

    /// <summary>Moves the clock to when the next round begins, 10, 20, 30 seconds and so on from the start.</summary>
    public void MoveToTheNextRound() => Clock.Advance(Round - TimeSpan.FromTicks(Now.Ticks % Round.Ticks));

    /// <summary>
    /// Goes through the next round with the read of the Pi's chip stuck in it. That read is still out afterwards.
    /// </summary>
    public async Task<HungCall> RunRoundWithTheReadStuckAsync()
    {
        var hung = HangThePi();
        int looks = _looks.Count;
        MoveToTheNextRound();
        await ReachAsync(hung);

        // The look is over, so only the read that is stuck is held to its deadline.
        await AssertBecomesAsync(() => _looks.Count > looks, "no look came while the Pi's read was stuck");
        Clock.Advance(PiTemperatureLimits.ReadDeadline);
        await AssertRoundEndedAsync();
        return hung;
    }

    /// <summary>
    /// Takes one photo that is over at once and says this, or comes without a number, and says what the camera may do
    /// after it.
    /// </summary>
    public HeatStage? TakePhoto(double? celsius)
    {
        Heat.BeginProgram();
        Heat.JudgeCamera(celsius);
        Heat.EndProgram();
        return Heat.JudgeNow();
    }

    /// <summary>Makes the next read of the Pi's chip hang, until the test lets it go or ends.</summary>
    public HungCall HangThePi() => KeepHung(Pi.HangRead());

    /// <summary>Makes the next read of the camera's power hang, until the test lets it go or ends.</summary>
    public HungCall HangThePower() => KeepHung(Power.HangRead());

    /// <summary>Makes whoever takes the looks hang from the next one on, and says when one is held.</summary>
    public Task HoldLooks()
    {
        _holdsLooks = true;
        return _heldLook.Task;
    }

    /// <summary>Lets go of whoever took a look and hangs.</summary>
    public void LetTheLookGo()
    {
        _holdsLooks = false;
        _lookLetGo.TrySetResult();
    }

    /// <summary>Lets go of everything that still hangs, and sees the watch end.</summary>
    public async Task EndAsync()
    {
        LetTheLookGo();
        foreach (var hung in _hung) hung.LetGo();
        Assert.That(await CameraBench.OutcomeOfAsync(Watch.StopAsync()), Is.Null);
    }

    /// <summary>Waits until a round has ended now, failing when none does in real time.</summary>
    public Task AssertRoundEndedAsync() =>
        AssertBecomesAsync(() => LastRoundEnded >= Now, $"no round ended at {Now.TotalSeconds} s");

    /// <summary>Waits until the call that hangs is in.</summary>
    public static async Task ReachAsync(HungCall hung) =>
        await AssertBecomesAsync(() => hung.Reached.IsCompleted, "the read that hangs was never made");

    /// <summary>Waits until this holds, failing with these words if it doesn't in real time.</summary>
    public static async Task AssertBecomesAsync(Func<bool> holds, string otherwise)
    {
        long since = TimeProvider.System.GetTimestamp();
        while (!holds() && TimeProvider.System.GetElapsedTime(since) < Patience) await Task.Yield();

        Assert.That(holds(), Is.True, otherwise);
    }

    /// <summary>Remembers a call that hangs, so the test's end lets go of it.</summary>
    private HungCall KeepHung(HungCall hung)
    {
        _hung.Add(hung);
        return hung;
    }
}

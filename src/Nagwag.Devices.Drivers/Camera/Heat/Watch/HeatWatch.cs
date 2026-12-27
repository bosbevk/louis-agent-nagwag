using Nagwag.Devices.Drivers.Board.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat.Power;

namespace Nagwag.Devices.Drivers.Camera.Heat.Watch;

/// <summary>
/// Keeps an eye on the camera's heat by itself, whether or not anybody takes a photo. Every 10 seconds it tells the
/// camera's heat how warm the Pi's chip is, and looks whether the camera has its power.
/// </summary>
/// <remarks>
/// Active Object: it goes round on a task of its own, and everybody else asks <see cref="CameraHeat"/> for what it
/// found. So a read the kernel holds never holds up a photo, and a photo that hangs never keeps the heat unwatched.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class HeatWatch(CameraHeat heat, PiTemperatureReader pi, ICameraPower power, TimeProvider clock)
{
    private readonly Lock _gate = new();
    private readonly CameraPowerReader _power = new(power, clock);

    // The beat of the rounds, once it has started, and the rounds themselves.
    private PeriodicTimer? _beat;
    private Task _rounds = Task.CompletedTask;
    private bool _isStopped;

    // When the read of the Pi's chip that was judged last began, or none before the first.
    private long? _judgedReadAt;

    /// <summary>The camera's heat it tells, which is the one its camera is asked about.</summary>
    internal CameraHeat Heat => heat;

    /// <summary>
    /// Begins the first round now, and hands each look at the camera's power to this, which tells the camera's heat of
    /// it. A second start does nothing, and a watch that can't start, or was stopped, throws.
    /// </summary>
    internal void Start(Action<CameraLook, CameraPowerStatus> takeLook)
    {
        lock (_gate)
        {
            if (_isStopped) throw new InvalidOperationException();
            if (_beat is not null) return;

            var beat = new PeriodicTimer(HeatLimits.WatchPeriod, clock);
            _beat = beat;
            _rounds = Task.Run(() => GoRoundAsync(beat, takeLook));
        }
    }

    /// <summary>
    /// Waits until the first round has ended, 2 seconds at most, or until this is cancelled. It never fails, so whoever
    /// waited asks the camera's heat what is known now.
    /// </summary>
    internal async Task WaitForTheFirstRoundAsync(CancellationToken cancellationToken) =>
        await heat.FirstRoundEnded.WaitAsync(HeatLimits.FirstRoundDeadline, clock, cancellationToken)
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

    /// <summary>
    /// Begins no other round, and waits for one that is under way for 2 seconds at most. A round that is stuck for
    /// longer is left alone, which is no failure.
    /// </summary>
    internal async Task StopAsync() =>
        await TakeTheStop().WaitAsync(HeatLimits.WatchStopDeadline, clock)
            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

    /// <summary>Whether somebody has asked it to stop.</summary>
    private bool IsStopped
    {
        get
        {
            lock (_gate)
                return _isStopped;
        }
    }

    /// <summary>Ends the beat, so no other round begins, and gives the rounds to wait for.</summary>
    private Task TakeTheStop()
    {
        lock (_gate)
        {
            _isStopped = true;
            _beat?.Dispose();
            return _rounds;
        }
    }

    /// <summary>Goes round now and then at each beat, until the beat ends.</summary>
    private async Task GoRoundAsync(PeriodicTimer beat, Action<CameraLook, CameraPowerStatus> takeLook)
    {
        do
        {
            // Side by side, so a read that hangs costs its own answer and puts off nobody else's.
            await Task.WhenAll(JudgeThePiAsync(), LookAtThePowerAsync(takeLook));

            // Its end and never its beginning: a round that is stuck must not look like one that is over.
            heat.HearOfARoundsEnd();
        } while (await beat.WaitForNextTickAsync());
    }

    /// <summary>Reads how warm the Pi's chip is, and tells the heat of a new number, or that none came.</summary>
    private async Task JudgeThePiAsync()
    {
        var read = await pi.ReadAsync(CancellationToken.None);

        // While reads fail, the reader gives its last good number again. That one is no new reading: it says how warm
        // the chip was then, so it counts as a read that didn't come.
        bool isNew = read is not null && read.ReadBeganAt != _judgedReadAt;
        heat.JudgePi(isNew ? read : null);
        if (isNew) _judgedReadAt = read?.ReadBeganAt;
    }

    /// <summary>Looks once whether the camera has its power, and hands on what it found.</summary>
    private async Task LookAtThePowerAsync(Action<CameraLook, CameraPowerStatus> takeLook)
    {
        // Asked for before the read, so a photo that begins or ends during it makes the look count for nothing.
        var look = heat.BeginLook();
        var status = await _power.ReadStatusAsync(CancellationToken.None);

        // Whoever took the looks may have closed down since.
        if (IsStopped) return;

        try
        {
            takeLook(look, status);
        }
        catch (Exception)
        {
            // The watch goes on. Nobody knows what came of this look, so the camera no longer counts as resting.
            heat.TakeLook(look, CameraPowerStatus.NotKnown, holdsAChild: false);
        }
    }
}

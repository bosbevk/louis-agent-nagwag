using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Drivers.Motors;
using Nagwag.Devices.Drivers.Motors.Hardware;
using Nagwag.Devices.Drivers.Motors.Notes;
using Nagwag.Devices.Emulators.Head;
using Nagwag.Devices.Emulators.Tests.Clocks;

namespace Nagwag.Devices.Emulators.Tests.Camera.Rigs;

/// <summary>
/// The real head's driver, qualified and ready, over two pretend motors that rest away from home and land a little off.
/// They take time to turn, so the rig's clock moves on by itself while a call is under way.
/// </summary>
public sealed class HeadDriverRig : IAimMountRig
{
    /// <summary>How far each motor lands from its pulse's angle, too little to change a whole degree.</summary>
    private const double LandsOffDegrees = 0.3;

    /// <summary>How long, in real time, the driver may take over one pass, or over saying that a call ended.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly PretendServo _pan;
    private readonly PretendServo _tilt;
    private readonly HeadDriver _driver;

    /// <summary>A driver whose head has been found steady where it rests.</summary>
    public HeadDriverRig()
    {
        var limits = HeadLimits.Provisional;
        _pan = new PretendServo(Clock, limits.PanCalibration, Resting.PanDegrees);
        _tilt = new PretendServo(Clock, limits.TiltCalibration, Resting.TiltDegrees);
        _pan.LandOffBy(LandsOffDegrees);
        _tilt.LandOffBy(LandsOffDegrees);
        _driver = new HeadDriver(_pan, _pan, _tilt, _tilt, limits, new UnreadJournal(), Clock);

        // A pass has read once both motors have answered, so the one with fewer answers counts.
        var pump = new ClockPump(Clock, limits.LoopPeriod, () => Math.Min(_pan.AnsweredReads, _tilt.AnsweredReads),
            Patience);

        // A call gets the longest it may take, and two passes more, since it begins and ends between passes.
        var twoPasses = 2 * limits.LoopPeriod;
        Mount = new PumpedMount(_driver, pump, limits.LongestCall + twoPasses);
        pump.RunAsync("The head's start", () => _driver.QualifyAsync(CancellationToken.None),
            limits.SettleBound + twoPasses).GetAwaiter().GetResult();
    }

    /// <summary>The clock the driver and both motors run on, which moves only while a call needs it to.</summary>
    public FakeTimeProvider Clock { get; } = new();

    /// <inheritdoc />
    public IAimMount Mount { get; }

    /// <summary>Away from home on both axes, so a driver that only says home is caught.</summary>
    public AimAngles Resting { get; } = new(7, -4);

    /// <summary>Neither motor takes a pulse or a stop any more.</summary>
    public void FailHead()
    {
        _pan.FailWrites();
        _tilt.FailWrites();
    }

    /// <summary>Neither motor's angle can be read any more.</summary>
    public void LoseHeadPosition()
    {
        _pan.FailReads();
        _tilt.FailReads();
    }

    /// <summary>
    /// Stops the driver and waits for its loop to end, with the motors mended first so they can be told.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        _pan.Mend();
        _tilt.Mend();
        using var patience = new CancellationTokenSource(Patience);
        await _driver.StopAsync(patience.Token);
    }

    /// <summary>A journal nobody reads: the contract asks nothing of what the driver notes.</summary>
    private sealed class UnreadJournal : IHeadJournal
    {
        /// <summary>Lets the note go.</summary>
        public void Write(HeadNote note)
        {
        }
    }
}

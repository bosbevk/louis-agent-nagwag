using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Emulators.Tests.Presence.Rigs;

/// <summary>
/// The real presence driver over the pretend lines and radar, started as the device service starts it, within the
/// provisional limits on the real clock: both lines low and no frame sent, so nobody is there and the radar is unheard.
/// </summary>
public sealed class PresenceSensorDriverRig : IPresenceRig
{
    private readonly PresenceSensorDriver _driver;

    /// <summary>Builds the driver and starts it.</summary>
    public PresenceSensorDriverRig()
    {
        _driver = new PresenceSensorDriver(new PretendSensorLine(), new PretendSensorLine(), new PretendRadarPort(),
            PresenceLimits.Provisional, new UnreadJournal(), TimeProvider.System);

        // The start reads both lines once and hands the loops on, so it has already ended when it returns.
        _driver.QualifyAsync(CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public IPresenceSensor Sensor => _driver;

    /// <summary>Signals the driver's loops to end.</summary>
    public ValueTask DisposeAsync() => _driver.DisposeAsync();

    /// <summary>A journal nobody reads: the contract asks nothing of what the driver notes.</summary>
    private sealed class UnreadJournal : IPresenceJournal
    {
        /// <summary>Lets the note go.</summary>
        public void Write(PresenceNote note)
        {
        }
    }
}

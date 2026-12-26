using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Fakes;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Emulators.Presence;

namespace Nagwag.Devices.Drivers.IntegrationTests.Presence.Bench;

/// <summary>
/// The bench's presence rig over pretend lines, with the driver a test put on its stage, so what the rig itself does
/// is tested with no pin and no port.
/// </summary>
public sealed class StagedPresenceRig : BenchPresenceRig
{
    /// <summary>A rig on the stage that is set now.</summary>
    public StagedPresenceRig() : base(Current.RadarIsHeard, Current.Lines, Current.BuildDriver, Current.Time)
    {
    }

    /// <summary>The stage of every rig built from now on. A bench case can hand nothing to the rig it builds.</summary>
    internal static Stage Current { get; set; } = new();

    /// <summary>What stands around a rig: unless a test says otherwise, a driver that does all it is asked.</summary>
    internal sealed class Stage
    {
        private int _driversBuilt;

        /// <summary>Whether the rig's radar can be heard.</summary>
        public bool RadarIsHeard { get; init; }

        /// <summary>The rig's lines, which count who takes one and who lets them go.</summary>
        public PretendSensorLines Lines { get; } = new();

        /// <summary>The clock the rig and its driver are on.</summary>
        public TimeProvider Time { get; init; } = new WaitedClock();

        /// <summary>The driver a rig gets.</summary>
        public ScriptedDriver Driver { get; } = new();

        /// <summary>How the driver is made over the rig's lines, when it isn't the scripted one.</summary>
        public Func<ISensorLines, IPresenceJournal, TimeProvider, DriverRoles>? MakeDriver { get; init; }

        /// <summary>How many drivers somebody began to build.</summary>
        public int DriversBuilt => Volatile.Read(ref _driversBuilt);

        /// <summary>Builds the driver, and remembers that somebody tried.</summary>
        internal DriverRoles BuildDriver(ISensorLines lines, IPresenceJournal journal, TimeProvider time)
        {
            Interlocked.Increment(ref _driversBuilt);
            return MakeDriver?.Invoke(lines, journal, time) ?? DriverRoles.Of(Driver);
        }
    }

    /// <summary>A driver that does what a test wrote for it, and counts what it was asked.</summary>
    internal sealed class ScriptedDriver : IPresenceSensor, IQualifies, IStops
    {
        private int _checks;
        private int _stops;

        /// <summary>How it proves its hardware.</summary>
        public Func<CancellationToken, Task> Qualify { get; set; } = _ => Task.CompletedTask;

        /// <summary>What comes before each of its answers.</summary>
        public Func<Task> Hold { get; set; } = () => Task.CompletedTask;

        /// <summary>Why its radar isn't ok at this check, counted from one, or none when it is.</summary>
        public Func<int, PartReason?> RadarReason { get; set; } = _ => null;

        /// <summary>How it stops.</summary>
        public Func<CancellationToken, Task> Stop { get; set; } = _ => Task.CompletedTask;

        /// <summary>How often its health was asked for.</summary>
        public int Checks => Volatile.Read(ref _checks);

        /// <summary>How often it was asked to stop.</summary>
        public int Stops => Volatile.Read(ref _stops);

        /// <inheritdoc />
        public double RadarReachMetres
        {
            get
            {
                Hold().GetAwaiter().GetResult();
                return 5.0;
            }
        }

        /// <inheritdoc />
        public Task QualifyAsync(CancellationToken cancellationToken) => Qualify(cancellationToken);

        /// <inheritdoc />
        public async Task<PresenceReading> ReadAsync(CancellationToken cancellationToken)
        {
            await Hold().ConfigureAwait(false);
            return new PresenceReading(new RadarReading(detected: false, metres: 0), new HeatReading(false));
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken)
        {
            int check = Interlocked.Increment(ref _checks);
            await Hold().ConfigureAwait(false);

            var radar = RadarReason(check) is { } reason
                ? new PartHealth(DevicePart.Radar, PartCondition.Unavailable, reason)
                : PartHealth.Ok(DevicePart.Radar);
            return [radar, PartHealth.Ok(DevicePart.HeatSensor)];
        }

        /// <inheritdoc />
        public Task StopAsync(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _stops);
            return Stop(cancellationToken);
        }
    }
}

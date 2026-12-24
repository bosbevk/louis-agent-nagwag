using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.Qualification;
using Nagwag.Devices.Contract.Stopping;
using Nagwag.Devices.Contract.Testing.Presence.Rigs;
using Nagwag.Devices.Drivers.Gpio;
using Nagwag.Devices.Drivers.IntegrationTests.Bench;
using Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;
using Nagwag.Devices.Drivers.Presence;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Drivers.Presence.Hardware.Serial;
using Nagwag.Devices.Drivers.Presence.Notes;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Hosting.Qualification;
using Nagwag.Devices.Service.Hosting.Stopping;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Presence.Wiring;

namespace Nagwag.Devices.Drivers.IntegrationTests.Presence.Bench;

/// <summary>
/// The Eye's own PIR and radar on the bench, behind the driver that watches them and wired as the device service has
/// them. Each scene a person sets in front of them is a type of its own.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public abstract class BenchPresenceRig : IBenchRig, IPresenceRig
{
    /// <summary>How long a radar that is to be heard may take to come up, once its driver watches it.</summary>
    private static readonly TimeSpan RadarDeadline = TimeSpan.FromSeconds(5);

    /// <summary>How long to wait between two looks at that radar.</summary>
    private static readonly TimeSpan RadarLook = TimeSpan.FromMilliseconds(100);

    private readonly ISensorLines _lines;
    private readonly DriverRoles _driver;
    private readonly TimeProvider _time;
    private readonly BenchBound _bound;

    /// <summary>The real driver over the board's own pins and port, none of which it opens yet.</summary>
    private protected BenchPresenceRig(bool radarIsHeard) : this(radarIsHeard, GpioLines.Create(),
        (lines, time) => DriverRoles.Of(WireUp(lines, name => new SerialRadarPort(name), time)), TimeProvider.System)
    {
    }

    /// <summary>The driver this makes over these lines, which are the rig's to let go.</summary>
    private protected BenchPresenceRig(bool radarIsHeard, ISensorLines lines,
        Func<ISensorLines, TimeProvider, DriverRoles> makeDriver, TimeProvider time)
    {
        RadarIsHeard = radarIsHeard;
        _lines = lines;
        _time = time;
        _bound = new BenchBound(time);

        try
        {
            _driver = makeDriver(lines, time);
        }
        catch
        {
            // Nobody gets a rig that failed here, so nobody else can let its lines go.
            lines.Dispose();
            throw;
        }

        Sensor = new BoundedPresenceSensor(_driver.Sensor, _bound, ReadDeadline, CheckDeadline);
    }

    /// <inheritdoc cref="IBenchRig.Part" />
    public static BenchPart Part => BenchPart.Presence;

    /// <inheritdoc cref="IBenchRig.QualifyDeadline" />
    public static TimeSpan QualifyDeadline => new QualificationOptions().Deadline;

    /// <summary>
    /// How long a whole check may take. The contract's longest check looks at the health twice, so it gets both of
    /// those waits and some room.
    /// </summary>
    public static TimeSpan WholeCheckDeadline => 2 * CheckDeadline + IBenchRig.Room;

    /// <inheritdoc cref="IBenchRig.StopDeadline" />
    public static TimeSpan StopDeadline => new OrderlyStopOptions().Deadline;

    /// <summary>How long one reading of the sensors may take.</summary>
    public static TimeSpan ReadDeadline => new PresenceOptions().ReadDeadline;

    /// <summary>How long one look at the sensors' health may take.</summary>
    public static TimeSpan CheckDeadline => new HealthOptions().CheckDeadline;

    /// <inheritdoc />
    public IPresenceSensor Sensor { get; }

    /// <inheritdoc />
    public bool RadarIsHeard { get; }

    /// <inheritdoc />
    public bool HasCallsRunning => _bound.HasCallsRunning;

    /// <summary>The board's two pin files, and the port the radar is wired to.</summary>
    public static IReadOnlyList<string> Nodes(string deviceRoot) =>
    [
        Path.Combine(deviceRoot, "gpiomem"),
        Path.Combine(deviceRoot, "gpiochip0"),
        Path.Combine(deviceRoot, Path.GetRelativePath("/dev", new PresenceWiringOptions().RadarPortName))
    ];

    /// <summary>
    /// Has the driver start its watch, and then waits for a radar that is to be heard, since its first frames take a
    /// moment to come.
    /// </summary>
    public async Task QualifyAsync(CancellationToken cancellationToken)
    {
        await _driver.Start.QualifyAsync(cancellationToken).ConfigureAwait(false);
        if (RadarIsHeard) await WaitForTheRadarAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            // The driver's loops still read the lines until it has stopped. One that is deaf to its token, or blocks
            // its thread, is left behind when the time is up, so it can't keep the lines.
            await Task.Run(() => _driver.End.StopAsync(cancellationToken), CancellationToken.None)
                .WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lines.Dispose();
        }
    }

    /// <summary>The same stop within its deadline, for whoever knows the rig only from the contract.</summary>
    public async ValueTask DisposeAsync()
    {
        await _bound.StopAsync(StopAsync, StopDeadline, $"the stop of {GetType().Name}").ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    /// <summary>The driver on the pins and the port the device service has it on, all of them handed in.</summary>
    internal static PresenceSensorDriver WireUp(ISensorLines lines, Func<string, IRadarSerialPort> makePort,
        TimeProvider time)
    {
        var wiring = new PresenceWiringOptions();
        var journal = new OutputJournal(TestContext.Out, time);
        return new PresenceSensorDriver(lines.TakeLine(wiring.HeatSensorPin), lines.TakeLine(wiring.RadarOutPin),
            makePort(wiring.RadarPortName), PresenceLimits.Provisional, journal, time);
    }

    /// <summary>Looks at the radar's health until it is ok, or fails with its last reason when time is up.</summary>
    private async Task WaitForTheRadarAsync(CancellationToken cancellationToken)
    {
        long began = _time.GetTimestamp();
        while (true)
        {
            var parts = await _driver.Sensor.CheckHealthAsync(cancellationToken).ConfigureAwait(false);
            var radar = parts.Single(part => part.Part == DevicePart.Radar);
            if (radar.Reason is not { } reason) return;

            if (_time.GetElapsedTime(began) >= RadarDeadline)
                throw new InvalidOperationException(
                    $"the {radar.Part.Wire()} wasn't ok within {RadarDeadline}, and last said {reason.Wire()}");

            await Task.Delay(RadarLook, _time, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Nobody is in front of the sensors.</summary>
    public sealed class BenchEmptyRoomRig() : BenchPresenceRig(radarIsHeard: true);

    /// <summary>Someone stands in front of the sensors.</summary>
    public sealed class BenchSomeoneThereRig() : BenchPresenceRig(radarIsHeard: true);

    /// <summary>Someone stands there and the radar's data wire is off, so only its output line says so.</summary>
    public sealed class BenchUnheardRadarRig() : BenchPresenceRig(radarIsHeard: false);

    /// <summary>One driver in each of the three roles a rig has for it. The rig stops it.</summary>
    internal sealed record DriverRoles(IPresenceSensor Sensor, IQualifies Start, IStops End)
    {
        /// <summary>A driver that has all three roles.</summary>
        public static DriverRoles Of<TDriver>(TDriver driver) where TDriver : IPresenceSensor, IQualifies, IStops =>
            new(driver, driver, driver);
    }

    /// <summary>Puts what the driver notes in the case's own output, for whoever reads the run.</summary>
    private sealed class OutputJournal(TextWriter output, TimeProvider time) : IPresenceJournal
    {
        /// <inheritdoc />
        public void Write(PresenceNote note)
        {
            var now = time.GetUtcNow().UtcDateTime;
            output.WriteLine($"{now:O} {note.Part.Wire()} {note.Cause.Wire()} {note.Failure?.Message}");
        }
    }
}

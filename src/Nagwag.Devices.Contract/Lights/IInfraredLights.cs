using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Lights;

/// <summary>
/// The camera's 940 nm lights, behind a driver that protects them: it refuses to switch them on while a trip, a
/// lockout or its own doubt holds, and keeps that across a restart.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface IInfraredLights : IReportsHealth
{
    /// <summary>
    /// Switches the lights on, once the driver has written down that they may be on; it throws, with nothing lit, when
    /// its protection refuses.
    /// </summary>
    Task TurnOnAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Switches the lights off, proves the output dark, and writes down that they are off. An off is answered after
    /// the stop too.
    /// </summary>
    Task TurnOffAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Reads back whether the lights are lit now. It refuses before qualification and after the stop, and a read-back
    /// the hardware doesn't answer in time throws; either keeps no fault and leaves the output as it is.
    /// </summary>
    Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The lights' latest trusted reading with the time it was read, answered from memory at once without asking the
    /// hardware. Before qualification, after the stop, once their loop has ended or once the reading is older than the
    /// stale age, it throws no response, never an old value.
    /// </summary>
    LightsSample ReadLatest();

    /// <summary>
    /// Holds the lights dark at once, until the program ends, waiting for no other call and writing nothing down.
    /// </summary>
    void AssertInhibit();

    /// <summary>
    /// The lights' orderly stop: their own loop ended, the output off and proved dark, and that written down. A driver
    /// that never qualified writes nothing.
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken);
}

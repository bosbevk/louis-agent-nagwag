namespace Nagwag.Devices.Drivers.IntegrationTests.Bench.Bounds;

/// <summary>
/// A real part set up for one bench case. Its type says, before any rig is built, which part it drives, what it will
/// open and how long it may take.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public interface IBenchRig
{
    /// <summary>
    /// What a whole check gets on top of the waits it may add up, for everything that lies between them. Nobody has
    /// measured on the Pi yet how much that is.
    /// </summary>
    static TimeSpan Room { get; } = TimeSpan.FromSeconds(5);

    /// <summary>The part it drives.</summary>
    static abstract BenchPart Part { get; }

    /// <summary>How long its driver may take to prove its hardware.</summary>
    static abstract TimeSpan QualifyDeadline { get; }

    /// <summary>
    /// How long a whole check on it may take, from its first call to its last. It is longer than all the waits of the
    /// rig's longest check together.
    /// </summary>
    static abstract TimeSpan WholeCheckDeadline { get; }

    /// <summary>How long it may take to stop.</summary>
    static abstract TimeSpan StopDeadline { get; }

    /// <summary>
    /// Whether a call a check made to its driver still runs, past its deadline or not. Its qualification, its stop and
    /// the check itself are counted by whoever bounds them.
    /// </summary>
    bool HasCallsRunning { get; }

    /// <summary>The device files it will open, under the folder that holds them, <c>/dev</c> on the Pi.</summary>
    static abstract IReadOnlyList<string> Nodes(string deviceRoot);

    /// <summary>Has its driver prove the hardware, before a check may use the part.</summary>
    Task QualifyAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Stops its driver and then lets go of what it opened, even when the driver couldn't stop. That failure still
    /// comes through.
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken);
}

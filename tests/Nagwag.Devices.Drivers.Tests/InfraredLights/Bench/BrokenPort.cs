using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Emulators.Lights;

namespace Nagwag.Devices.Drivers.Tests.InfraredLights.Bench;

/// <summary>
/// The pretend lights behind a port a test can break: its read throws before it gives back a task, as a port with a
/// bug would, and its inhibit throws without asserting, as a bus that didn't answer.
/// </summary>
public sealed class BrokenPort(PretendLightsHardware hardware) : ILightsHardware
{
    private int _readOutputCalls;
    private int _brokenReads;

    /// <summary>Whether each read throws at once.</summary>
    public bool IsReadBroken { get; set; }

    /// <summary>Whether each inhibit throws, asserting nothing.</summary>
    public bool IsInhibitBroken { get; set; }

    /// <inheritdoc />
    public LightsLimits Limits => hardware.Limits;

    /// <inheritdoc />
    public Task SwitchAsync(LightsOutput output, CancellationToken cancellationToken) =>
        hardware.SwitchAsync(output, cancellationToken);

    /// <summary>How many times the output was read back, answered or not.</summary>
    public int ReadOutputCalls => Volatile.Read(ref _readOutputCalls);

    /// <summary>The pretend lights' read-back, counted.</summary>
    public Task<LightsOutput> ReadOutputAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _readOutputCalls);
        return hardware.ReadOutputAsync(cancellationToken);
    }

    /// <summary>How many reads threw because the read was broken.</summary>
    public int BrokenReads => Volatile.Read(ref _brokenReads);

    /// <summary>The pretend lights' read, or a throw before any task once the read is broken, counted.</summary>
    public Task<LightsReading> ReadAsync(CancellationToken cancellationToken)
    {
        if (!IsReadBroken)
            return hardware.ReadAsync(cancellationToken);

        Interlocked.Increment(ref _brokenReads);
        throw new InvalidOperationException("the port's own bug");
    }

    /// <summary>The pretend lights' inhibit, or a throw once the inhibit is broken.</summary>
    public void AssertInhibit()
    {
        if (IsInhibitBroken)
            throw new IOException("the inhibit's own bus");
        hardware.AssertInhibit();
    }
}

using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.Protection;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// Switches the lights' output and reads it back, each within its deadline: the read-back is the one way the driver
/// trusts that they are dark. A switch that doesn't answer in time, or an output it can't prove dark, is inhibited,
/// for good, before the fault is reported.
/// </summary>
/// <remarks>
/// Balking, with a bounded Guarded Suspension: a token can't bound hardware that ignores it, so a call past its
/// deadline is walked away from and remembered. While it still hangs no second call of its kind starts: on balks, an
/// off skips its switch, and a read-back waits for the hung one within its own deadline. So calls never pile up on
/// hardware that doesn't answer, and every read-back of the output goes through this one place.
/// </remarks>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class LightsSwitch(ILightsHardware hardware, InhibitLatch inhibit, TimeProvider time)
{
    private Task? _hangingSwitch;
    private Task? _hangingRead;

    /// <summary>Whether a switch or a read-back walked away from still hangs.</summary>
    private bool IsHanging => _hangingSwitch is { IsCompleted: false } || _hangingRead is { IsCompleted: false };

    /// <summary>
    /// Switches the output off and proves it dark; a switch or a read-back that fails or doesn't answer in time, or an
    /// output that reads back on, is a fault of the lights, and the inhibit darkens them anyway.
    /// </summary>
    public async Task EstablishOffAsync(CancellationToken cancellationToken)
    {
        // A switch still hanging is never joined: the inhibit asserted at its deadline holds the output dark, and the
        // read-back proves it.
        if (_hangingSwitch is not { IsCompleted: false })
            await SwitchAsync(LightsOutput.Off);

        var output = await ReadBackAsync(cancellationToken) ?? throw Inhibited(PartReason.NoResponse);
        if (output != LightsOutput.Off)
            throw Inhibited(PartReason.HardwareFault);
    }

    /// <summary>Tries to switch the output off and prove it dark, answering whether it could.</summary>
    public async Task<bool> TryEstablishOffAsync(CancellationToken cancellationToken)
    {
        try
        {
            await EstablishOffAsync(cancellationToken);
            return true;
        }
        catch (PartFailedException)
        {
            return false;
        }
    }

    /// <summary>
    /// Refuses, as hardware that doesn't answer, while a switch or a read-back walked away from still hangs, so on
    /// waits until the hardware answers again.
    /// </summary>
    public void ThrowIfHanging()
    {
        if (IsHanging)
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);
    }

    /// <summary>Switches the output on within the switch's deadline, refusing while a call still hangs.</summary>
    public Task SwitchOnAsync()
    {
        ThrowIfHanging();
        return SwitchAsync(LightsOutput.On);
    }

    /// <summary>
    /// Reads the output back within a read's deadline, answering nothing for one that fails or doesn't answer in
    /// time. A read-back walked away from that still hangs is waited for first, within the same deadline, and its
    /// answer never used, since it began before.
    /// </summary>
    public async Task<LightsOutput?> ReadBackAsync(CancellationToken cancellationToken)
    {
        var deadline = hardware.Limits.ReadDeadline;
        var started = time.GetTimestamp();
        if (!await OutwaitHangingReadAsync(deadline, cancellationToken))
            return null;

        // What is left of the deadline once the hung read let go; none left means no fresh read is started.
        var left = deadline - time.GetElapsedTime(started);
        if (left <= TimeSpan.Zero)
            return null;

        Task<LightsOutput>? reading = null;
        try
        {
            reading = hardware.ReadOutputAsync(cancellationToken);
            return await reading.WaitAsync(left, time, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            // A read left running, whether it timed out or its caller gave up, is remembered, never joined.
            if (reading is { IsCompleted: false })
                _hangingRead = reading;
        }
    }

    /// <summary>
    /// Switches the output within the switch's deadline; a switch that fails, or doesn't answer in time, is no
    /// response, the inhibit asserted first, and one walked away from is remembered.
    /// </summary>
    private async Task SwitchAsync(LightsOutput output)
    {
        // No caller's token reaches a switch, and it is waited for on its deadline alone: a switch begun runs to its
        // end or to its deadline, so a switch is only ever walked away from with the inhibit asserted.
        Task? switching = null;
        try
        {
            switching = hardware.SwitchAsync(output, CancellationToken.None);
            await switching.WaitAsync(hardware.Limits.SwitchDeadline, time);
        }
        catch (Exception)
        {
            // Whatever the port threw, a cancellation of its own too, the output's state is unknown.
            if (switching is { IsCompleted: false })
                _hangingSwitch = switching;
            throw Inhibited(PartReason.NoResponse);
        }
    }

    /// <summary>
    /// Waits, within the time given, for a read-back walked away from to finish, answering whether it has; one that
    /// fails at last has finished all the same.
    /// </summary>
    private async Task<bool> OutwaitHangingReadAsync(TimeSpan within, CancellationToken cancellationToken)
    {
        if (_hangingRead is not { IsCompleted: false } hanging)
            return true;

        try
        {
            await hanging.WaitAsync(within, time, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Past the time given, or the hung read failed or was given up by its own caller; which one is told by
            // whether it has finished.
        }

        return hanging.IsCompleted;
    }

    /// <summary>
    /// Asserts the inhibit, then gives the fault to report, so the lights are dark whatever the caller does.
    /// </summary>
    private PartFailedException Inhibited(PartReason reason)
    {
        inhibit.Assert();
        return new PartFailedException(DevicePart.InfraredLights, reason);
    }
}

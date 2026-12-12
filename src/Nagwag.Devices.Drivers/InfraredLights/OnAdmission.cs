using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.Loop;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// Decides, under the driver's turn, whether an on may switch the lights: it checks, saves the marker before the LEDs
/// can light, and checks again last. An on refused or given up after saving the marker clears it again, so it leaves
/// no session behind.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class OnAdmission(ProtectionState state, LightsSwitch lightsSwitch, LightsMonitor monitor)
{
    /// <summary>Lets an on go on to its switch, or throws why it may not, with the marker as it found it.</summary>
    public void Admit(List<ProtectionNote> notes, CancellationToken cancellationToken)
    {
        state.ThrowUnlessOnMayGoAhead();

        // A switch or a read-back still hanging is hardware that doesn't answer: refused before a marker is saved.
        lightsSwitch.ThrowIfHanging();

        // The marker is on the disk before the LEDs can light, so a power cut while they are lit is never missed.
        var history = state.History!;
        var marking = !history.MayBeOn;
        if (marking && !state.SaveProtecting(history with { MayBeOn = true }, notes))
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.ProtectionLockout);

        try
        {
            ThrowUnlessStillAdmitted(cancellationToken);
        }
        catch (Exception) when (marking)
        {
            // Nothing was switched, so the marker this on saved is cleared as it was, cooling after use left closed;
            // a clear that fails locks the lights out, and the refusal goes on as it came.
            state.SaveProtecting(state.History! with { MayBeOn = false }, notes);
            throw;
        }
    }

    /// <summary>
    /// The last checks before the switch: on may still go ahead, the loop still watches, and the caller still wants it.
    /// </summary>
    private void ThrowUnlessStillAdmitted(CancellationToken cancellationToken)
    {
        // On asks for itself whether the loop still watches: the watchdog may not have ticked yet. A watchdog that
        // fires after this finds the lights may be on and asserts the inhibit.
        state.ThrowUnlessOnMayGoAhead();
        if (!monitor.IsFresh)
            throw new PartFailedException(DevicePart.InfraredLights, PartReason.NoResponse);

        // The caller's token is checked last, straight before the switch, so an on given up on never lights.
        cancellationToken.ThrowIfCancellationRequested();
    }
}

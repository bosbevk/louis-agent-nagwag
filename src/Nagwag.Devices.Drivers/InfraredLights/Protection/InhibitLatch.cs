using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Drivers.InfraredLights.Hardware;
using Nagwag.Devices.Drivers.InfraredLights.Notes;

namespace Nagwag.Devices.Drivers.InfraredLights.Protection;

/// <summary>
/// The one way the driver asks the hardware for its inhibit. Once asked, on is refused for good; an inhibit the
/// hardware didn't take holds the lights as a hardware fault and is owed, and the loop and the watchdog assert it
/// again until it holds, whatever the marker says.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal sealed class InhibitLatch(ILightsHardware hardware, ProtectionState state)
{
    private int _owed;
    private int _noted;

    /// <summary>Whether an inhibit was asked for that the hardware hasn't yet taken.</summary>
    public bool IsOwed => Volatile.Read(ref _owed) == 1;

    /// <summary>Asserts the inhibit, and throws what the hardware threw, the inhibit still owed.</summary>
    public void Assert()
    {
        state.MarkInhibited();
        try
        {
            hardware.AssertInhibit();
            Interlocked.Exchange(ref _owed, 0);
        }
        catch (Exception)
        {
            Owe();
            throw;
        }
    }

    /// <summary>
    /// Asserts the inhibit and never throws, as the loop and the watchdog's timer need; a failure is noted once per run
    /// of failures, and the inhibit stays owed.
    /// </summary>
    public void TryAssert(List<ProtectionNote> notes)
    {
        try
        {
            Assert();
        }
        catch (Exception)
        {
            // Noted only by the call that turned a held inhibit into an owed one, so a dead bus doesn't flood the log.
            if (Interlocked.Exchange(ref _noted, 1) == 0)
                notes.Add(new ProtectionNote(ProtectionCause.InhibitFailed));
            return;
        }

        Interlocked.Exchange(ref _noted, 0);
    }

    /// <summary>Asserts an owed inhibit again, and does nothing when none is owed.</summary>
    public void RetryIfOwed(List<ProtectionNote> notes)
    {
        if (IsOwed)
            TryAssert(notes);
    }

    /// <summary>Marks the inhibit owed, and the lights a fault of the hardware until it holds.</summary>
    private void Owe()
    {
        Interlocked.Exchange(ref _owed, 1);
        state.Keep(new PartFailedException(DevicePart.InfraredLights, PartReason.HardwareFault));
    }
}
